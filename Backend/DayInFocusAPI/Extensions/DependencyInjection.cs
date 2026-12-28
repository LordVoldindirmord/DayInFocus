using DayInFocus.DAL.Context;
using DayInFocus.DAL.Interfaces;
using DayInFocus.DAL.Repositories;
using DayInFocus.DAL.Seeder;
using DayInFocus.DAL.Seeder.Interfaces;
using DayInFocus.DAL.Seeder.Seeders;
using DayInFocus.Service.Account.Implementations;
using DayInFocus.Service.Account.Interfaces;
using DayInFocus.Service.Auth.Implementations;
using DayInFocus.Service.Auth.Interfaces;
using DayInFocus.Service.Common.Implementations;
using DayInFocus.Service.Common.Interfaces;
using DayInFocus.Service.Entertainment.Implementations;
using DayInFocus.Service.Entertainment.Interfaces;
using DayInFocus.Service.Habits.Implementations;
using DayInFocus.Service.Habits.Interfaces;
using DayInFocus.Service.News.Implementations;
using DayInFocus.Service.News.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DayInFocusAPI.Extensions
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddDayInFocusServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddDbContext(configuration);
            services.AddRepositories();
            services.AddServices(configuration);
            services.AddSeeder();

            return services;
        }

        /// <summary>Зарегистрировать контекст PostgreSQL.</summary>
        /// <param name="services">Коллекция сервисов приложения.</param>
        /// <param name="configuration">Конфигурация со строкой подключения DefaultConnection.</param>
        /// <exception cref="InvalidOperationException">Строка подключения отсутствует.</exception>
        private static void AddDbContext(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Строка подключения DefaultConnection не настроена");

            var settings = new NpgsqlConnectionStringBuilder(connectionString) { Timezone = "UTC" };

            services.AddDbContext<DayInFocusDbContext>(options => options.UseNpgsql(settings.ConnectionString));
        }

        /// <summary>Зарегистрировать репозитории на время запроса или области импорта.</summary>
        /// <param name="services">Коллекция сервисов приложения.</param>
        private static void AddRepositories(this IServiceCollection services)
        {
            services.AddScoped<IAccountRepository, AccountRepository>();
            services.AddScoped<IHabitRepository, HabitRepository>();
            services.AddScoped<IEntertainmentRepository, EntertainmentRepository>();
            services.AddScoped<INewsRepository, NewsRepository>();
            services.AddScoped<ISeedRepository, SeedRepository>();
            services.AddScoped<INewsImportRepository, NewsImportRepository>();
            services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        }

        /// <summary>Зарегистрировать сервисы кабинета, импорта, входа и почты.</summary>
        /// <param name="services">Коллекция сервисов приложения.</param>
        /// <param name="configuration">Конфигурация ограничений запросов.</param>
        private static void AddServices(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddHttpContextAccessor();
            services.AddScoped<IServiceExecutor, ServiceExecutor>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IHabitService, HabitService>();
            services.AddScoped<IEntertainmentService, EntertainmentService>();
            services.AddScoped<INewsService, NewsService>();
            services.AddSingleton<INewsImporter, NewsImporter>();
            services.AddHttpClient(
                nameof(NewsImporter),
                client =>
                {
                    client.Timeout = TimeSpan.FromSeconds(8);
                    client.MaxResponseContentBufferSize = 4 * 1024 * 1024;
                }
            );
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IOnboardingService, OnboardingService>();
            services.AddScoped<ISignInService, SignInService>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IEmailTemplateBuilder, EmailTemplateBuilder>();
            services.AddScoped<ILinkGenerator, DayInFocus.Service.Auth.Implementations.LinkGenerator>();
            services.AddSingleton<IEmailRateLimiter, EmailRateLimiter>();
            services.AddSingleton<ILoginRateLimiter, LoginRateLimiter>();
            services.AddAbuseProtection(configuration);
        }

        /// <summary>Зарегистрировать сидеры начальных данных.</summary>
        /// <param name="services">Коллекция сервисов приложения.</param>
        private static void AddSeeder(this IServiceCollection services)
        {
            services.AddScoped<IEntertainmentSeeder, EntertainmentSeeder>();
            services.AddScoped<IRoleSeeder, RoleSeeder>();
            services.AddSingleton<TarotStorage>();
            services.AddScoped<ITarotCardSeeder, TarotCardSeeder>();
            services.AddScoped<INewsCatalogSeeder, NewsCatalogSeeder>();
            services.AddScoped<ISeeder, Seeder>();
        }
    }
}