using DayInFocus.DAL.Context;
using DayInFocus.Domain.Entity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.DataProtection;
using DayInFocusAPI.Authentication;
using DayInFocus.Service.Auth.Implementations;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace DayInFocusAPI.Extensions
{
    /// <summary>
    /// Настройка Identity
    /// </summary>
    public static class IdentityExtension
    {
        /// <summary>
        /// Добавить Identity в middleware
        /// </summary>
        public static void AddIdentity(this IServiceCollection services)
        {
            services
                .AddDataProtection()
                .SetApplicationName("DayInFocus");

            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<ITicketStore, IdentityTicketStore>();
            services.AddScoped<IdentityCookieEvents>();

            services.AddCookie();
            services
                .AddOptions<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme)
                .Configure<ITicketStore>((options, store) => options.SessionStore = store);

            services.AddIdentityCore<UserEntity>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
                options.SignIn.RequireConfirmedEmail = true;
            })
            .AddErrorDescriber<RussianPasswordErrorDescriber>()
            .AddRoles<RoleEntity>()
            .AddSignInManager()
            .AddEntityFrameworkStores<DayInFocusDbContext>()
            .AddDefaultTokenProviders();
        }

        /// <summary>
        /// Добавить работу с Cookie
        /// </summary>
        /// <param name="services"></param>
        private static void AddCookie(this IServiceCollection services)
        {
            services
                .AddAuthentication(IdentityConstants.ApplicationScheme)
                .AddCookie(IdentityConstants.ApplicationScheme, options =>
                {
                    options.Cookie.Name = "DayInFocus";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.ExpireTimeSpan = TimeSpan.FromDays(7);
                    options.SlidingExpiration = true;

                    options.EventsType = typeof(IdentityCookieEvents);
                });
        }
    }
}