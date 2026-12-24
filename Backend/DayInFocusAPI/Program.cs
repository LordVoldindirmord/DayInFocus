using DayInFocusAPI.ErrorHandling;
using DayInFocusAPI.Extensions;
using DayInFocusAPI.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDayInFocusAuth(builder.Configuration);
builder.Services.AddControllersWithJson();
builder.Services.AddFrontendCors();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

var app = builder.Build();

await app.SeedDatabaseAsync();

app.UseMiddleware<RequestDiagnosticsMiddleware>();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors(ServiceCollectionExtension.FRONTEND_POLICY_CORS_NAME);
app.UseMiddleware<AuthRateLimitMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }