using DayInFocusAPI.ErrorHandling;
using DayInFocusAPI.Extensions;
using DayInFocusAPI.RateLimiting;
using Scalar.AspNetCore;

// Крайние календарные даты кабинета являются обычными датами PostgreSQL.
AppContext.SetSwitch(
    "Npgsql.DisableDateTimeInfinityConversions",
    true
);

// Файловое логирование подключается до сборки и запуска API.
await WebApplication.RunWithFileLoggingAsync(
    args,
    BuildApplicationAsync
);

static async Task<WebApplication> BuildApplicationAsync(WebApplicationBuilder builder)
{
    // Настройка генерации документа OpenAPI.
    builder.Services.AddDayInFocusOpenApi();
    // Регистрация контекста БД, репозиториев, сервисов и сидеров.
    builder.Services.AddDayInFocusServices(builder.Configuration);
    // Настройка Identity и cookie-аутентификации.
    builder.Services.AddIdentity();
    // Регистрация политик доступа.
    builder.Services.AddAuthorizationPolicies();
    // Контроллеры, валидация запросов и настройки JSON.
    builder.Services.AddControllersWithJson();
    // Настройка доступа к API для фронтенда.
    builder.Services.AddFrontendCors();
    // ApiExceptionHandler формирует ответы, ProblemDetails нужен для резервной обработки.
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();

    var app = builder.Build();

    // Идентификатор запроса добавляется к ответу и логам до обработки исключений.
    app.UseMiddleware<RequestDiagnosticsMiddleware>();
    app.UseExceptionHandler();

    // Документ OpenAPI и интерфейс Scalar
    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();
    }

    // Заполнение БД начальными данными перед запуском сервера.
    await app.SeedDatabaseAsync();

    // Перенаправление на HTTPS, выбор маршрута и применение CORS.
    app.UseHttpsRedirection();
    app.UseRouting();
    app.UseCors(ServiceCollectionExtension.FRONTEND_POLICY_CORS_NAME);
    // Ограничение запросов к маршрутам аутентификации.
    app.UseMiddleware<AuthRateLimitMiddleware>();
    // Публичная раздача статических файлов из каталога File.
    app.UsePublicStorageFiles();
    app.UseStaticFiles();
    // Проверка cookie и прав доступа перед вызовом контроллеров.
    app.UseAuthentication();
    app.UseAuthorization();
    app.MapControllers();

    return app;
}

// Точка входа для интеграционных тестов.
public partial class Program { }