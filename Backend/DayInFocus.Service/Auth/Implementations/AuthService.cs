using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DayInFocus.DAL.Context;
using DayInFocus.Domain.DTO.Request.Auth;
using DayInFocus.Domain.DTO.Response.Auth;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.Enum;
using DayInFocus.Domain.Extensions;
using DayInFocus.Domain.InternalModel.Auth;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Auth.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace DayInFocus.Service.Auth.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly IOnboardingService _onboarding;
        private readonly IDataProtector _protector;
        private readonly TimeProvider _clock;
        private readonly DayInFocusDbContext _context;
        private readonly ILoginRateLimiter _loginRateLimiter;
        private readonly UserManager<UserEntity> _userManager;
        private readonly ISignInService _signInService;
        private readonly IEmailService _emailService;
        private readonly ILogger<AuthService> _logger;
        private readonly ILinkGenerator _linkGenerator;
        private readonly IEmailTemplateBuilder _emailTemplateBuilder;

        public AuthService(
            IOnboardingService onboarding,
            IDataProtectionProvider protectionProvider,
            TimeProvider clock,
            DayInFocusDbContext context,
            UserManager<UserEntity> userManager,
            ISignInService signInService,
            IEmailService emailService,
            ILogger<AuthService> logger,
            ILinkGenerator linkGenerator,
            IEmailTemplateBuilder emailTemplateBuilder,
            ILoginRateLimiter loginRateLimiter)
        {
            _onboarding = onboarding;
            _protector = protectionProvider.CreateProtector("DayInFocus.CompleteOnboarding.v1");
            _clock = clock;
            _context = context;
            _loginRateLimiter = loginRateLimiter;
            _userManager = userManager;
            _signInService = signInService;
            _emailService = emailService;
            _logger = logger;
            _linkGenerator = linkGenerator;
            _emailTemplateBuilder = emailTemplateBuilder;
        }

        /// <inheritdoc/>
        public async Task<InternalResponse<LoginResponse>> ConfirmEmailAsync(ConfirmEmailRequest request)
        {
            var user = await _userManager.FindByIdAsync(request.UserId.ToString());

            if (user == null)
                return CreatorResponse.NotFound<LoginResponse>("Пользователь не найден");

            if (user.EmailConfirmed)
                return CreatorResponse.Conflict<LoginResponse>("Email уже подтвержден");

            // При гонке только один запрос обновит запись с исходным ConcurrencyStamp.
            var result = await _userManager.ConfirmEmailAsync(
                user,
                request.Token
            );

            if (!result.Succeeded)
            {
                if (result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure)))
                    return CreatorResponse.Conflict<LoginResponse>("Состояние аккаунта изменилось. Повторите вход");

                var errors = string.Join(
                    "; ",
                    result.Errors.Select(error => error.Description)
                );

                return CreatorResponse.BadRequest<LoginResponse>(errors);
            }

            return await ContinueLoginAsync(
                user,
                rememberMe: false
            );
        }

        /// <inheritdoc/>
        public async Task<InternalResponse<LoginResponse>> CompleteOnboardingAsync(CompleteOnboardingRequest request)
        {
            var ticket = ReadTicket(request.OnboardingToken);

            if (ticket == null)
                return InvalidTicket();

            UserEntity user;

            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                var account = await LockedAccount(ticket.UserId)
                    .SingleOrDefaultAsync();

                // После ожидания блокировки заново учитываем срок и результат параллельного выбора.
                if (account == null || account.OnboardingCompletedAt != null
                    || account.SecurityStamp != ticket.SecurityStamp || ticket.ExpiresAt <= _clock.GetUtcNow())
                    return InvalidTicket();

                var denied = await CheckAccountAsync(account);

                if (denied != null)
                    return denied;

                var result = await _onboarding.CompleteAsync(
                    account,
                    request.TopicIds
                );

                if (!result.IsSuccess)
                    return result.Repack<LoginResponse>();

                await transaction.CommitAsync();
                user = account;
            }

            return await ContinueLoginAsync(
                user,
                ticket.RememberMe
            );
        }

        /// <inheritdoc/>
        public Task<InternalResponse<bool>> ForgotPasswordAsync(ForgotPasswordRequest request) =>
            SendAccountEmailAsync(
                request.Email,
                isPasswordReset: true
            );

        /// <inheritdoc/>
        public async Task<InternalResponse<LoginResponse>> LoginAsync(LoginRequest request)
        {
            UserEntity? user;

            // Поиск пользователя по логину или email.
            if (request.LoginOrEmail.Contains('@'))
                user = await _userManager.FindByEmailAsync(request.LoginOrEmail);
            else
                user = await _userManager.FindByNameAsync(request.LoginOrEmail);

            // Один Id объединяет вход по логину и email; неизвестные значения хранятся как хеши.
            var identityKey = GetLoginIdentityKey(
                user,
                request.LoginOrEmail
            );
            var retryAfter = _loginRateLimiter.TryAcquire(identityKey);

            if (retryAfter > TimeSpan.Zero)
                return new InternalResponse<LoginResponse>
                {
                    StatusCode = StatusCode.TooManyRequests,
                    Description = "Слишком много попыток входа. Повторите позже",
                    RetryAfterSeconds = (int)Math.Ceiling(retryAfter.TotalSeconds),
                };

            if (user == null)
                return CreatorResponse.Unauthorized<LoginResponse>("Неверный Login/Email или пароль");

            // До проверки пароля состояние блокировки не раскрывается.
            var isPasswordValid = await _userManager.CheckPasswordAsync(
                user,
                request.Password
            );

            if (!isPasswordValid)
                return CreatorResponse.Unauthorized<LoginResponse>("Неверный Login/Email или пароль");

            return await ContinueLoginAsync(
                user,
                request.RememberMe
            );
        }

        /// <inheritdoc/>
        public async Task<InternalResponse<RegisterResponse>> RegisterAsync(RegisterRequest request)
        {
            // Проверка занятости Email
            var existingByEmail = await _userManager.FindByEmailAsync(request.Email);

            if (existingByEmail != null)
                return CreatorResponse.Conflict<RegisterResponse>("Пользователь с таким Email уже существует");

            // Проверка занятости Login
            var existingByLogin = await _userManager.FindByNameAsync(request.Login);

            if (existingByLogin != null)
                return CreatorResponse.Conflict<RegisterResponse>("Пользователь с таким Login уже существует");

            // Создание пользователя
            var user = new UserEntity
            {
                Email = request.Email,
                UserName = request.Login,
            };

            // Регистрация и добавление темы не должны пропустить друг друга в параллельных транзакциях.
            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    await _context.Database.ExecuteSqlRawAsync("""LOCK TABLE "NewsTopics" IN SHARE MODE""");

                    var createResult = await _userManager.CreateAsync(
                        user,
                        request.Password
                    );

                    if (!createResult.Succeeded)
                    {
                        var duplicateEmail = createResult.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateEmail));
                        var duplicateLogin = createResult.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateUserName));

                        if (duplicateEmail)
                            return CreatorResponse.Conflict<RegisterResponse>("Пользователь с таким Email уже существует");

                        if (duplicateLogin)
                            return CreatorResponse.Conflict<RegisterResponse>("Пользователь с таким Login уже существует");

                        var errors = string.Join(
                            "; ",
                            createResult.Errors
                                .Select(error => error.Description)
                                .Distinct()
                        );

                        return CreatorResponse.BadRequest<RegisterResponse>(errors);
                    }

                    var addRoleResult = await _userManager.AddToRoleAsync(
                        user,
                        UserRole.User.RoleToDbString()
                    );

                    if (!addRoleResult.Succeeded)
                    {
                        var errors = string.Join(
                            "; ",
                            addRoleResult.Errors.Select(error => error.Description)
                        );
                        _logger.LogError(
                            "Не удалось назначить роль новому пользователю: {Errors}",
                            errors
                        );

                        return CreatorResponse.InternalError<RegisterResponse>("Не удалось создать учетную запись");
                    }

                    await _context.Database.ExecuteSqlAsync($"""
                        INSERT INTO "UserInterests" ("UserId", "NewsTopicId", "IsSelected", "Weight")
                        SELECT {user.Id}, "Id", FALSE, 0 FROM "NewsTopics"
                        """);

                    await transaction.CommitAsync();
                }
                catch (DbUpdateException exception) when (exception.InnerException is PostgresException
                {
                    SqlState: PostgresErrorCodes.UniqueViolation,
                    ConstraintName: "EmailIndex" or "UserNameIndex"
                } postgresException)
                {
                    var field = postgresException.ConstraintName == "EmailIndex" ? "Email" : "Login";

                    return CreatorResponse.Conflict<RegisterResponse>($"Пользователь с таким {field} уже существует");
                }
            }

            // Аккаунт уже создан: ошибка подготовки письма также не отменяет регистрацию.
            try
            {
                var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var link = _linkGenerator.GetConfirmEmailLink(
                    user.Id,
                    token
                );
                var body = _emailTemplateBuilder.BuildConfirmEmail(link);

                var result = await _emailService.SendEmailAsync(
                    user.Email!,
                    "Подтверждение регистрации",
                    body
                );

                return CreatorResponse.Ok(
                    new RegisterResponse
                    {
                        AccountCreated = true,
                        ConfirmationEmailSent = result.IsSent,
                        RetryAfterSeconds = result.IsSent ? null : (int)Math.Ceiling(result.RetryAfter.TotalSeconds),
                    },
                    result.IsSent
                        ? "Регистрация успешна. Письмо подтверждения передано SMTP-серверу"
                        : "Аккаунт создан. " + DescribeRateLimit(result.RetryAfter)
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Не удалось отправить письмо подтверждения созданного аккаунта"
                );

                return CreatorResponse.Ok(
                    new RegisterResponse { AccountCreated = true },
                    "Аккаунт создан, но письмо подтверждения не отправлено. Запросите повторную отправку позже"
                );
            }
        }

        /// <inheritdoc/>
        public Task<InternalResponse<bool>> ResendConfirmationAsync(ResendConfirmationRequest request) =>
            SendAccountEmailAsync(
                request.Email,
                isPasswordReset: false
            );

        /// <inheritdoc/>
        public async Task<InternalResponse<bool>> ResetPasswordAsync(ResetPasswordRequest request)
        {
            // Поиск самого пользователя
            var user = await _userManager.FindByIdAsync(request.UserId.ToString());

            if (user == null)
                return CreatorResponse.NotFound<bool>("Пользователь с таким Id не найден");

            // Проверка, подтвержден ли Email
            if (!await _userManager.IsEmailConfirmedAsync(user))
                return CreatorResponse.Conflict<bool>("Email не подтвержден");

            // Сброс пароля
            var resetResult = await _userManager.ResetPasswordAsync(
                user,
                request.Token,
                request.NewPassword
            );

            if (!resetResult.Succeeded)
            {
                var errors = string.Join(
                    "; ",
                    resetResult.Errors
                        .Select(e => e.Description)
                        .Distinct()
                );

                return CreatorResponse.BadRequest<bool>(errors);
            }

            return CreatorResponse.Ok(
                true,
                "Пароль успешно изменен"
            );
        }

        /// <inheritdoc/>
        public async Task<InternalResponse<bool>> LogoutAsync()
        {
            await _signInService.SignOutAsync();

            return CreatorResponse.Ok(
                true,
                "Выход выполнен успешно"
            );
        }

        /// <summary>
        /// Обрабатывает запрос почтовой инструкции, не раскрывая публично наличие и состояние аккаунта.
        /// </summary>
        /// <param name="email">Адрес из проверенного запроса.</param>
        /// <param name="isPasswordReset">True для сброса пароля подтвержденного аккаунта;
        /// false для повторного подтверждения неподтвержденного аккаунта.</param>
        /// <returns>Одинаковый нейтральный ответ 200 с true независимо от наличия аккаунта,
        /// состояния подтверждения, ограничения частоты и ошибок обработки.
        /// True означает обработку запроса, без подтверждения отправки письма.
        /// Реальные причины и ошибки сохраняются в служебных журналах.</returns>
        private async Task<InternalResponse<bool>> SendAccountEmailAsync(
            string email,
            bool isPasswordReset)
        {
            var operation = isPasswordReset ? nameof(ForgotPasswordAsync) : nameof(ResendConfirmationAsync);
            var response = CreatorResponse.Ok(
                true,
                "Запрос обработан. Если для указанного Email доступна эта операция, проверьте почту с инструкциями. Если письма нет, повторите запрос позже"
            );

            try
            {
                var user = await _userManager.FindByEmailAsync(email);

                if (user == null)
                {
                    _logger.LogInformation(
                        "Запрос {Operation} обработан без отправки: аккаунт отсутствует",
                        operation
                    );

                    return response;
                }

                var confirmed = await _userManager.IsEmailConfirmedAsync(user);

                if (confirmed != isPasswordReset)
                {
                    _logger.LogInformation(
                        "Запрос {Operation} обработан без отправки: состояние подтверждения аккаунта {UserId} не подходит",
                        operation,
                        user.Id
                    );

                    return response;
                }

                var token = isPasswordReset
                    ? await _userManager.GeneratePasswordResetTokenAsync(user)
                    : await _userManager.GenerateEmailConfirmationTokenAsync(user);
                var link = isPasswordReset
                    ? _linkGenerator.GetResetPasswordLink(
                        user.Id,
                        token
                    )
                    : _linkGenerator.GetConfirmEmailLink(
                        user.Id,
                        token
                    );
                var body = isPasswordReset
                    ? _emailTemplateBuilder.BuildResetPasswordEmail(link)
                    : _emailTemplateBuilder.BuildConfirmEmail(link);
                var subject = isPasswordReset ? "Сброс пароля" : "Подтверждение регистрации";

                var result = await _emailService.SendEmailAsync(
                    user.Email!,
                    subject,
                    body
                );

                if (!result.IsSent)
                {
                    _logger.LogWarning(
                        "Запрос {Operation} обработан без отправки: ограничение отправки для аккаунта {UserId}, осталось {RetryAfterSeconds} с",
                        operation,
                        user.Id,
                        (int)Math.Ceiling(result.RetryAfter.TotalSeconds)
                    );
                }
                else
                {
                    _logger.LogInformation(
                        "Письмо для {Operation} аккаунта {UserId} принято SMTP-сервером",
                        operation,
                        user.Id
                    );
                }
            }
            catch (Exception ex)
            {
                // Ошибка обработки также не должна служить признаком существования аккаунта.
                _logger.LogError(
                    ex,
                    "Ошибка обработки почтового запроса {Operation}",
                    operation
                );
            }

            return response;
        }

        /// <summary>
        /// Формирует сообщение об оставшемся интервале отправки.
        /// </summary>
        /// <param name="retryAfter">Время до следующей попытки.</param>
        /// <returns>Описание ограничения с округлением ожидания вверх до целой секунды.</returns>
        private static string DescribeRateLimit(TimeSpan retryAfter) =>
            $"Достигнут лимит отправки писем. Повторите через {(int)Math.Ceiling(retryAfter.TotalSeconds)} с";

        /// <summary>
        /// Получить общий ключ аккаунта для логина и email либо хеш неизвестного идентификатора.
        /// </summary>
        /// <param name="user">Найденный аккаунт либо null.</param>
        /// <param name="login">Проверенный непустой идентификатор из DTO.</param>
        /// <returns>Ключ ограниченной длины без исходного неизвестного логина или email.</returns>
        private static string GetLoginIdentityKey(
            UserEntity? user,
            string login)
        {
            if (user != null)
                return "user:" + user.Id.ToString("N");

            var bytes = Encoding.UTF8.GetBytes(login.ToUpperInvariant());
            var hash = SHA256.HashData(bytes);

            return "missing:" + Convert.ToHexString(hash);
        }

        /// <summary>
        /// Проверяет актуальность доказательства входа и состояние аккаунта. При завершенном
        /// выборе удерживает блокировку от изменения пароля до записи сессии в отдельном контексте.
        /// </summary>
        /// <param name="verified">Аккаунт после успешной проверки или сохранения выбора.</param>
        /// <param name="rememberMe">Сохранить ли cookie между сеансами браузера.</param>
        /// <returns>Сессия, запрос первичного выбора или отказ без выдачи сессии.</returns>
        /// <exception cref="Exception">Ошибка чтения, защиты токена или выдачи сессии.</exception>
        private async Task<InternalResponse<LoginResponse>> ContinueLoginAsync(
            UserEntity verified,
            bool rememberMe)
        {
            var stamp = verified.SecurityStamp;
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // После ожидания блокировки нужна свежая версия, даже если Identity уже загрузил пользователя.
            var user = await LockedAccount(verified.Id)
                .AsNoTracking()
                .SingleOrDefaultAsync();

            if (user == null || stamp == null || user.SecurityStamp != stamp)
                return CreatorResponse.Unauthorized<LoginResponse>("Учетные данные изменились. Повторите вход");

            var denied = await CheckAccountAsync(user);

            if (denied != null)
                return denied;

            if (user.OnboardingCompletedAt == null)
            {
                var topics = await _onboarding.GetTopicsAsync(user.Id);

                if (topics.Count == 0)
                    return CreatorResponse.Conflict<LoginResponse>("Каталог тем пуст. Повторите вход позже");

                var ticket = new OnboardingTicket
                {
                    UserId = user.Id,
                    SecurityStamp = stamp,
                    RememberMe = rememberMe,
                    ExpiresAt = _clock
                        .GetUtcNow()
                        .AddMinutes(10),
                };
                var token = _protector.Protect(JsonSerializer.Serialize(ticket));
                await transaction.CommitAsync();

                return CreatorResponse.Ok(
                    new LoginResponse
                    {
                        RequiresInterestSelection = true,
                        Topics = topics,
                        OnboardingToken = token,
                    },
                    "Выберите хотя бы одну тему"
                );
            }

            var roles = await _userManager.GetRolesAsync(user);
            var primaryRole = roles.FirstOrDefault() ?? UserRole.User.RoleToDbString();
            var response = new LoginResponse
            {
                RequiresInterestSelection = false,
                Login = user.UserName!,
                Role = primaryRole.DbStringToRole(),
            };

            await _signInService.SignInAsync(
                user,
                rememberMe
            );
            await transaction.CommitAsync();

            return CreatorResponse.Ok(
                response,
                "Вход выполнен успешно"
            );
        }

        /// <summary>
        /// Сериализует изменения аккаунта, сохраняя возможность вставить сессию с внешним ключом.
        /// </summary>
        /// <param name="userId">Идентификатор аккаунта.</param>
        /// <returns>Запрос для выполнения внутри транзакции с блокировкой до ее завершения.</returns>
        private IQueryable<UserEntity> LockedAccount(Guid userId) =>
            _context.Users.FromSql($"""SELECT * FROM "AspNetUsers" WHERE "Id" = {userId} FOR NO KEY UPDATE""");

        /// <summary>
        /// Проверяет общие условия доступа после установления личности.
        /// </summary>
        /// <param name="user">Актуальная учетная запись.</param>
        /// <returns>Отказ 403 либо <c>null</c>, если можно продолжить вход.</returns>
        /// <exception cref="Exception">Ошибка проверки блокировки Identity.</exception>
        private async Task<InternalResponse<LoginResponse>?> CheckAccountAsync(UserEntity user)
        {
            if (await _userManager.IsLockedOutAsync(user))
                return CreatorResponse.Forbidden<LoginResponse>("Учетная запись заблокирована");

            if (!user.EmailConfirmed)
                return CreatorResponse.Forbidden<LoginResponse>("Email не подтвержден. Проверьте почту");

            return null;
        }

        /// <summary>
        /// Снимает защиту только с токена первичного выбора. Срок проверяется под блокировкой.
        /// </summary>
        /// <param name="token">Полученная от клиента строка.</param>
        /// <returns>Данные входа либо <c>null</c> для чужого формата или неверной защиты.</returns>
        private OnboardingTicket? ReadTicket(string token)
        {
            try
            {
                return JsonSerializer.Deserialize<OnboardingTicket>(_protector.Unprotect(token));
            }
            catch (CryptographicException)
            {
                return null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>
        /// Формирует общий отказ без раскрытия состояния аккаунта.
        /// </summary>
        /// <returns>Ответ 401 с предложением заново войти.</returns>
        private static InternalResponse<LoginResponse> InvalidTicket() =>
            CreatorResponse.Unauthorized<LoginResponse>("Временный токен недействителен. Повторите вход");
    }
}