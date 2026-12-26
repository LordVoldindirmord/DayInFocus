using DayInFocusAPI.ErrorHandling;
using DayInFocusAPI.Extensions;
using DayInFocusAPI.RateLimiting;
using Scalar.AspNetCore;

await WebApplication.RunWithFileLoggingAsync(
    args,
    BuildApplicationAsync
);

static async Task<WebApplication> BuildApplicationAsync(WebApplicationBuilder builder)
{
    builder.Services.AddDayInFocusOpenApi();
    builder.Services.AddDayInFocusServices(builder.Configuration);
    builder.Services.AddIdentity();
    builder.Services.AddAuthorizationPolicies();
    builder.Services.AddControllersWithJson();
    builder.Services.AddFrontendCors();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();

    var app = builder.Build();

    app.UseMiddleware<RequestDiagnosticsMiddleware>();
    app.UseExceptionHandler();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();
    }

    await app.SeedDatabaseAsync();

    app.UseHttpsRedirection();
    app.UseRouting();
    app.UseCors(ServiceCollectionExtension.FRONTEND_POLICY_CORS_NAME);
    app.UseMiddleware<AuthRateLimitMiddleware>();
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    return app;
}

public partial class Program { }