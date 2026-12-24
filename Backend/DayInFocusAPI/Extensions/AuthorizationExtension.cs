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

        /// <summary>
        /// Доступ для администратора или модератора
        /// </summary>
        public const string ADMIN_OR_MODERATOR = "AdminOrModerator";


        public static IServiceCollection AddAuthorizationPolicies(this IServiceCollection services)
        {
            services.AddAuthorization(options =>
            {
                // Только Admin
                options.AddPolicy(ADMIN_ONLY, policy =>
                    policy.RequireRole(
                        UserRole.Admin.RoleToDbString()
                    )
                );

                // Admin или Moderator
                options.AddPolicy(ADMIN_OR_MODERATOR, policy =>
                    policy.RequireRole(
                        UserRole.Admin.RoleToDbString(),
                        UserRole.Moderator.RoleToDbString()
                    )
                );


            });

            return services;
        }
    }
}