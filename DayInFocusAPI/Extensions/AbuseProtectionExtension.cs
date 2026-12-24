using DayInFocus.Domain.InternalModel.Auth;
using DayInFocusAPI.RateLimiting;

namespace DayInFocusAPI.Extensions
{
    /// <summary>
    /// Регистрация настроек ограниченной защиты авторизации одного экземпляра приложения.
    /// </summary>
    public static class AbuseProtectionExtension
    {
        public static IServiceCollection AddAbuseProtection(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services
                .AddOptions<LoginRateLimitOptions>()
                .Bind(configuration.GetSection(LoginRateLimitOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services
                .AddOptions<EmailRateLimitOptions>()
                .Bind(configuration.GetSection(EmailRateLimitOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services
                .AddOptions<AuthRequestRateLimitOptions>()
                .Bind(configuration.GetSection(AuthRequestRateLimitOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();
            services.AddSingleton<AuthRequestRateLimiter>();

            return services;
        }
    }
}