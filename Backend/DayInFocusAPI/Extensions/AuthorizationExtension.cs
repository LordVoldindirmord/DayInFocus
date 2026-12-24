using DayInFocus.Domain.Enum;
using DayInFocus.Domain.Extensions;

namespace DayInFocusAPI.Extensions
{
    /// <summary>
    /// Настройка авторизации и политик доступа
    /// </summary>
    public static class AuthorizationExtension
    {
        /// <summary>
        /// Доступ только для администратора
        /// </summary>
        public const string ADMIN_ONLY = "AdminOnly";

        public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
        {
            services.AddAuthorization(options =>
            {
                options.AddPolicy(
                    ADMIN_ONLY,
                    policy => policy.RequireRole(UserRole.Admin.RoleToDbString())
                );
            });

            return services;
        }
    }
}