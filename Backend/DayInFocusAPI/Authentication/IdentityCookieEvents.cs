using System.Security.Claims;
using DayInFocus.Domain.Entity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace DayInFocusAPI.Authentication
{
    public sealed class IdentityCookieEvents : CookieAuthenticationEvents
    {
        private readonly SignInManager<UserEntity> _signInManager;
        private readonly UserManager<UserEntity> _userManager;

        public IdentityCookieEvents(
            SignInManager<UserEntity> signInManager,
            UserManager<UserEntity> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        /// <inheritdoc/>
        public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
        {
            var value = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(
                value,
                out var userId
            ) || userId == Guid.Empty)
            {
                await RejectAsync(context);

                return;
            }

            // На каждом запросе проверяются существование аккаунта и актуальность SecurityStamp.
            var user = await _signInManager.ValidateSecurityStampAsync(context.Principal);

            if (user == null || !user.EmailConfirmed || user.OnboardingCompletedAt == null
                || await _userManager.IsLockedOutAsync(user))
            {
                await RejectAsync(context);

                return;
            }

            // Политики доступа и CurrentUserService получают актуальные claims, включая роли.
            var principal = await _signInManager.CreateUserPrincipalAsync(user);
            var previousClaims = GetClaims(context.Principal!);
            var currentClaims = GetClaims(principal);
            context.ReplacePrincipal(principal);

            // Сохраняем обновленный principal только при изменении claims; обычное продление штатное.
            if (!previousClaims.SequenceEqual(currentClaims))
                context.ShouldRenew = true;
        }

        /// <inheritdoc/>
        public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            return Task.CompletedTask;
        }

        /// <inheritdoc/>
        public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;

            return Task.CompletedTask;
        }

        /// <summary>
        /// Получить claims в стабильном порядке для определения необходимости сохранить новый билет.
        /// </summary>
        /// <param name="principal">Проверяемый principal.</param>
        /// <returns>Упорядоченные значения типа, значения и издателей claims.</returns>
        private static IEnumerable<(string Type, string Value, string ValueType, string Issuer, string OriginalIssuer)> GetClaims(
            ClaimsPrincipal principal) =>
                principal.Claims
                    .Select(claim => (claim.Type, claim.Value, claim.ValueType, claim.Issuer, claim.OriginalIssuer))
                    .OrderBy(
                        claim => claim.Type,
                        StringComparer.Ordinal
                    )
                    .ThenBy(
                        claim => claim.Value,
                        StringComparer.Ordinal
                    )
                    .ThenBy(
                        claim => claim.ValueType,
                        StringComparer.Ordinal
                    )
                    .ThenBy(
                        claim => claim.Issuer,
                        StringComparer.Ordinal
                    )
                    .ThenBy(
                        claim => claim.OriginalIssuer,
                        StringComparer.Ordinal
                    );

        /// <summary>
        /// Отклонить principal, отозвать серверный билет и очистить cookie текущего клиента.
        /// </summary>
        /// <param name="context">Контекст проверки cookie.</param>
        /// <returns>Задача отзыва сессии.</returns>
        /// <exception cref="Exception">Не удалось отозвать билет в хранилище.</exception>
        private static async Task RejectAsync(CookieValidatePrincipalContext context)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    }
}