using DayInFocus.Service.Auth.Interfaces;
using DayInFocus.Service.News.Implementations;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace DayInFocus.Tests;

internal sealed class TestApi(string? catalogRoot = null) : WebApplicationFactory<Program>
{
    internal readonly TestMailbox Mailbox = new();
    internal readonly TestRssHandler Rss = new();

    internal HttpClient Client() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost/api/"),
            AllowAutoRedirect = false,
        });

    /// <inheritdoc/>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        var root = catalogRoot ?? Environment.GetEnvironmentVariable("DAYINFOCUS_TEST_CONTENT_ROOT")
            ?? AppContext.BaseDirectory;

        builder.UseContentRoot(root);
        builder.UseSetting(
            "Database:ApplyMigrations",
            "true"
        );
        builder.UseSetting(
            "FileStorage:RootPath",
            Directory.CreateTempSubdirectory("dayinfocus-files-").FullName
        );

        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IEmailService>(Mailbox);
            services
                .AddHttpClient(nameof(NewsImporter))
                .ConfigurePrimaryHttpMessageHandler(() => Rss)
                .SetHandlerLifetime(Timeout.InfiniteTimeSpan);
        });
    }
}