using DayInFocus.DAL.Context;
using DayInFocus.DAL.Interfaces;
using DayInFocus.DAL.Repositories;
using DayInFocus.DAL.Seeder.Interfaces;
using DayInFocus.DAL.Seeder.Seeders;
using DayInFocus.Service.Auth.Implementations;
using DayInFocus.Service.Auth.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace DayInFocusAPI.Extensions
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddDayInFocusAuth(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Строка подключения DefaultConnection не настроена");

            services.AddDbContext<DayInFocusDbContext>(options => options.UseNpgsql(connectionString));
            services.AddHttpContextAccessor();
            services.AddScoped<IUserSessionRepository, UserSessionRepository>();
            services.AddScoped<IRoleSeeder, RoleSeeder>();
            services.AddScoped<ISeeder, Seeder>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<ISignInService, SignInService>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IEmailTemplateBuilder, EmailTemplateBuilder>();
            services.AddScoped<ILinkGenerator, DayInFocus.Service.Auth.Implementations.LinkGenerator>();
            services.AddSingleton<IEmailRateLimiter, EmailRateLimiter>();
            services.AddSingleton<ILoginRateLimiter, LoginRateLimiter>();
            services.AddAbuseProtection(configuration);
            services.AddIdentity();
            services.AddAuthorizationPolicies();

            return services;
        }
    }
}