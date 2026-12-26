using System.Security.Cryptography;
using System.Text;
using DayInFocus.DAL.Context;
using DayInFocus.Domain.DTO.Request.Auth;
using DayInFocus.Domain.DTO.Response.Auth;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.Enum;
using DayInFocus.Domain.Extensions;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Auth.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace DayInFocus.Service.Auth.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly DayInFocusDbContext _context;
        private readonly ILoginRateLimiter _loginRateLimiter;
        private readonly UserManager<UserEntity> _userManager;
        private readonly ISignInService _signInService;
        private readonly IEmailService _emailService;
        private readonly ILogger<AuthService> _logger;
        private readonly ILinkGenerator _linkGenerator;
        private readonly IEmailTemplateBuilder _emailTemplateBuilder;

        public AuthService(
            DayInFocusDbContext context,
            UserManager<UserEntity> userManager,
            ISignInService signInService,
            IEmailService emailService,
            ILogger<AuthService> logger,
            ILinkGenerator linkGenerator,
            IEmailTemplateBuilder emailTemplateBuilder,
            ILoginRateLimiter loginRateLimiter)
        {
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
        public async Task<InternalResponse<bool>> ConfirmEmailAsync(ConfirmEmailRequest request)
        {
            // Поиск пользователя по Id
            var user = await _userManager.FindByIdAsync(request.UserId.ToString());

            if (user == null)
                return CreatorResponse.NotFound<bool>("Пользователь не найден");

            // Проверка, подтвержден ли уже Email
            if (user.EmailConfirmed)
                return CreatorResponse.Conflict<bool>("Email уже подтвержден");

            // Подтверждение самого Email
            var confirmResult = await _userManager.ConfirmEmailAsync(user, request.Token);

            if (!confirmResult.Succeeded)
            {
                var errors = string.Join("; ", confirmResult.Errors.Select(e => e.Description));
                return CreatorResponse.BadRequest<bool>(errors);
            }

            return CreatorResponse.Ok(
                true,
                "Email успешно подтвержден"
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

            // Заблокированному пользователю не выдаются cookie и серверная сессия.
            if (await _userManager.IsLockedOutAsync(user))
                return CreatorResponse.Forbidden<LoginResponse>("Учетная запись заблокирована");

            if (!user.EmailConfirmed)
                return CreatorResponse.Forbidden<LoginResponse>("Email не подтвержден. Проверьте почту");

            // Все чтения для ответа завершаются до выдачи новой сессии.
            var role = await GetUserRole(user);
            var response = BuildLoginResponse(
                user,
                role
            );

            await _signInService.SignInAsync(
                user,
                isPersistent: request.RememberMe
            );

            return CreatorResponse.Ok(
                response,
                "Вход выполнен успешно"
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

            // Учетная запись и ее роль сохраняются одной транзакцией.
            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    var createResult = await _userManager.CreateAsync(user, request.Password);
                    if (!createResult.Succeeded)
                    {
                        var duplicateEmail = createResult.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateEmail));
                        var duplicateLogin = createResult.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.DuplicateUserName));
                        if (duplicateEmail)
                            return CreatorResponse.Conflict<RegisterResponse>("Пользователь с таким Email уже существует");

                        if (duplicateLogin)
                            return CreatorResponse.Conflict<RegisterResponse>("Пользователь с таким Login уже существует");

                        var errors = string.Join("; ", createResult.Errors.Select(error => error.Description).Distinct());
                        return CreatorResponse.BadRequest<RegisterResponse>(errors);
                    }

                    var addRoleResult = await _userManager.AddToRoleAsync(user, UserRole.User.RoleToDbString());
                    if (!addRoleResult.Succeeded)
                    {
                        var errors = string.Join("; ", addRoleResult.Errors.Select(error => error.Description));
                        _logger.LogError("Не удалось назначить роль новому пользователю: {Errors}", errors);
                        return CreatorResponse.InternalError<RegisterResponse>("Не удалось создать учетную запись");
                    }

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
            var resetResult = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);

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

            return CreatorResponse.Ok(true, "Пароль успешно изменен");
        }

        /// <inheritdoc/>
        public async Task<InternalResponse<bool>> LogoutAsync()
        {
            await _signInService.SignOutAsync();
            return CreatorResponse.Ok(true, "Выход выполнен успешно");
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

        private async Task<UserRole> GetUserRole(UserEntity user)
        {
            var roles = await _userManager.GetRolesAsync(user);

            var primaryRole = roles.FirstOrDefault() ?? UserRole.User.RoleToDbString();

            var role = primaryRole.DbStringToRole();

            return role;
        }

        private LoginResponse BuildLoginResponse(UserEntity user, UserRole role) => new LoginResponse()
        {
            Login = user!.UserName!,
            Role = role,
        };
    }
}