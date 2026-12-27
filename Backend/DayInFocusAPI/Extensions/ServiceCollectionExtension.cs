using DayInFocusAPI.Binding;
using DayInFocus.Domain.ResponseModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Cors.Infrastructure;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DayInFocusAPI.Extensions
{
    /// <summary>
    /// Регистрация контроллеров, формата JSON и CORS.
    /// </summary>
    public static class ServiceCollectionExtension
    {
        public const string FRONTEND_POLICY_CORS_NAME = "AllowFrontend";

        /// <summary>
        /// Контроллеры с единым форматом ошибок и перечислениями в виде строк.
        /// </summary>
        public static IServiceCollection AddControllersWithJson(this IServiceCollection services)
        {
            services
                .AddControllers(options => options.ModelBinderProviders.Insert(
                    0,
                    new CalendarDateBinder()
                ))
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.Converters.Add(new CalendarDateConverter());
                    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
                });

            services.AddCustomInvalidModelStateResponse();

            return services;
        }

        private static IServiceCollection AddCustomInvalidModelStateResponse(this IServiceCollection services)
        {
            services.Configure<ApiBehaviorOptions>(options =>
            {
                options.InvalidModelStateResponseFactory = actionContext =>
                {
                    var errors = actionContext.ModelState
                        .Where(kvp => kvp.Value?.Errors.Count > 0)
                        .SelectMany(kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage));

                    var response = new ApiResponse<object>
                    {
                        Description = string.Join("; ", errors),
                        Data = null,
                        IsSuccess = false,
                    };

                    return new BadRequestObjectResult(response);
                };
            });

            return services;
        }

        /// <summary>
        /// CORS для фронтенда с передачей cookie.
        /// </summary>
        public static IServiceCollection AddFrontendCors(this IServiceCollection services)
        {
            services.AddCors();
            services
                .AddOptions<CorsOptions>()
                .Configure<IConfiguration>((options, configuration) =>
                {
                    var origins = configuration
                        .GetSection("Frontend:AllowedOrigins")
                        .Get<string[]>()
                            ?? [];

                    options.AddPolicy(FRONTEND_POLICY_CORS_NAME, policy =>
                    {
                        policy
                            .WithOrigins(origins)
                            .AllowAnyHeader()
                            .AllowAnyMethod()
                            .AllowCredentials()
                            .WithExposedHeaders(DayInFocusAPI.ErrorHandling.RequestDiagnosticsMiddleware.REQUEST_ID_HEADER);
                    });
                });

            return services;
        }
    }
}