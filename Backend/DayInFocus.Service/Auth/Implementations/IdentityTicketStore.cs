using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using System.Security.Cryptography;
using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.Entity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using DayInFocus.Service.Auth.Attributes;

namespace DayInFocus.Service.Auth.Implementations
{
    public sealed class IdentityTicketStore : ITicketStore
    {
        private static readonly object PreviousSessionKey = new();

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IDataProtector _protector;
        private readonly TimeProvider _timeProvider;
        private readonly ILogger<IdentityTicketStore> _logger;

        public IdentityTicketStore(
            IServiceScopeFactory scopeFactory,
            IDataProtectionProvider protectionProvider,
            TimeProvider timeProvider,
            ILogger<IdentityTicketStore> logger)
        {
            _scopeFactory = scopeFactory;
            _protector = protectionProvider.CreateProtector("DayInFocus.IdentityTicketStore.v1");
            _timeProvider = timeProvider;
            _logger = logger;
        }

        /// <inheritdoc/>
        public Task<string> StoreAsync(AuthenticationTicket ticket) =>
            StoreAsync(
                ticket,
                CancellationToken.None
            );

        /// <inheritdoc/>
        public async Task<string> StoreAsync(
            AuthenticationTicket ticket,
            CancellationToken cancellationToken)
        {
            var session = CreateSession(
                Guid.NewGuid(),
                ticket
            );
            await using var scope = _scopeFactory.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IUserSessionRepository>();

            await repository.CreateAsync(
                session,
                _timeProvider.GetUtcNow(),
                cancellationToken
            );

            return session.Id.ToString("N");
        }

        /// <inheritdoc/>
        public async Task<string> StoreAsync(
            AuthenticationTicket ticket,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            var key = await StoreAsync(
                ticket,
                cancellationToken
            );

            if (httpContext.Items[PreviousSessionKey] is string previousKey)
                await RemoveAsync(
                    previousKey,
                    cancellationToken
                );

            return key;
        }

        /// <inheritdoc/>
        public Task RenewAsync(
            string key,
            AuthenticationTicket ticket) =>
                RenewAsync(
                    key,
                    ticket,
                    CancellationToken.None
                );

        /// <inheritdoc/>
        public async Task RenewAsync(
            string key,
            AuthenticationTicket ticket,
            CancellationToken cancellationToken)
        {
            if (!Guid.TryParseExact(
                key,
                "N",
                out var id
            ) || id == Guid.Empty)
                return;

            var session = CreateSession(
                id,
                ticket
            );
            await using var scope = _scopeFactory.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IUserSessionRepository>();

            await repository.RenewAsync(
                session,
                _timeProvider.GetUtcNow(),
                cancellationToken
            );
        }

        /// <inheritdoc/>
        public async Task RenewAsync(
            string key,
            AuthenticationTicket ticket,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            try
            {
                await RenewAsync(
                    key,
                    ticket,
                    cancellationToken
                );
            }
            catch (Exception exception) when (!httpContext.RequestAborted.IsCancellationRequested)
            {
                // Продление вызывается также из OnStarting, уже за пределами обычного HTTP-конвейера.
                _logger.LogError(
                    exception,
                    "Не удалось продлить сессию HTTP-запроса {RequestId}",
                    httpContext.TraceIdentifier
                );
                // Экземпляр исключения отмечен только в этом запросе: общий обработчик не дублирует запись.
                httpContext.Items[exception] = true;

                throw;
            }
        }

        /// <inheritdoc/>
        public Task<AuthenticationTicket?> RetrieveAsync(string key) =>
            RetrieveAsync(
                key,
                CancellationToken.None
            );

        /// <inheritdoc/>
        public async Task<AuthenticationTicket?> RetrieveAsync(
            string key,
            CancellationToken cancellationToken)
        {
            if (!Guid.TryParseExact(
                key,
                "N",
                out var id
            ) || id == Guid.Empty)
                return null;

            await using var scope = _scopeFactory.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IUserSessionRepository>();
            var session = await repository.FindActiveAsync(
                id,
                _timeProvider.GetUtcNow(),
                cancellationToken
            );

            if (session == null)
                return null;

            try
            {
                return TicketSerializer.Default.Deserialize(_protector.Unprotect(session.ProtectedTicket));
            }
            catch (CryptographicException exception)
            {
                // Поврежденный или недоступный после смены ключей билет не дает доступ.
                _logger.LogWarning(
                    exception,
                    "Не удалось расшифровать сессию {SessionId}",
                    id
                );

                return null;
            }
        }

        /// <inheritdoc/>
        public Task<AuthenticationTicket?> RetrieveAsync(
            string key,
            HttpContext httpContext,
            CancellationToken cancellationToken)
        {
            var endpoint = httpContext.GetEndpoint();

            // Иначе cookie middleware запомнит старый ключ и вызовет RenewAsync даже после
            // отзыва билета в ValidatePrincipal. Для нового входа всегда нужен StoreAsync.
            if (endpoint?.Metadata.GetMetadata<NewSessionAttribute>() != null)
            {
                httpContext.Items[PreviousSessionKey] = key;

                return Task.FromResult<AuthenticationTicket?>(null);
            }

            return RetrieveAsync(
                key,
                cancellationToken
            );
        }

        /// <inheritdoc/>
        public Task RemoveAsync(string key) =>
            RemoveAsync(
                key,
                CancellationToken.None
            );

        /// <inheritdoc/>
        public async Task RemoveAsync(
            string key,
            CancellationToken cancellationToken)
        {
            if (!Guid.TryParseExact(
                key,
                "N",
                out var id
            ) || id == Guid.Empty)
                return;

            await using var scope = _scopeFactory.CreateAsyncScope();
            var repository = scope.ServiceProvider.GetRequiredService<IUserSessionRepository>();

            await repository.RemoveAsync(
                id,
                cancellationToken
            );
        }

        /// <summary>
        /// Сформировать запись с защищенным билетом и сроком, установленным cookie middleware.
        /// </summary>
        /// <param name="id">Идентификатор сессии.</param>
        /// <param name="ticket">Билет с непустым Guid пользователя и сроком действия.</param>
        /// <returns>Запись для сохранения в БД.</returns>
        /// <exception cref="InvalidOperationException">В билете отсутствуют допустимые Id или срок.</exception>
        /// <exception cref="CryptographicException">Не удалось защитить билет.</exception>
        private UserSessionEntity CreateSession(
            Guid id,
            AuthenticationTicket ticket)
        {
            var userIdClaim = ticket.Principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(
                userIdClaim,
                out var userId
            ) || userId == Guid.Empty
                || !ticket.Properties.ExpiresUtc.HasValue)
                throw new InvalidOperationException("Билет должен содержать Id пользователя и срок действия");

            return new UserSessionEntity
            {
                Id = id,
                UserId = userId,
                ProtectedTicket = _protector.Protect(TicketSerializer.Default.Serialize(ticket)),
                ExpiresAt = ticket.Properties.ExpiresUtc.Value.ToUniversalTime(),
            };
        }
    }
}