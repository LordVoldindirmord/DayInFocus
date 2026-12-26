namespace DayInFocusAPI.Extensions
{
    public static class OpenApiExtension
    {
        public static IServiceCollection AddDayInFocusOpenApi(this IServiceCollection services)
        {
            services.AddOpenApi();

            return services;
        }
    }
}