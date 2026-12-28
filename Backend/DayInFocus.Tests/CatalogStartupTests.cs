using DayInFocus.DAL.Context;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Nodes;
using Xunit;

namespace DayInFocus.Tests;

internal static class CatalogStartupTests
{
    internal static async Task CheckAsync(DayInFocusDbContext db)
    {
        // Порядок соответствует запуску. Исправные предшествующие каталоги могут быть уже заполнены.
        await RejectAsync(
            "wwwroot/tarot/cards.json",
            "TarotCardSeeder.SeedAsync",
            null,
            "[5]",
            "justice.svg"
        );
        Assert.False(await db.TarotCards.AnyAsync());

        await RejectAsync(
            "SeedData/roles.json",
            "RoleSeeder.SeedRoleAsync",
            json => json[1]!["id"] = json[0]!["id"]!.ToString(),
            "[1]"
        );
        Assert.False(await db.Roles.AnyAsync());

        await RejectAsync(
            "SeedData/news.json",
            "NewsCatalogSeeder.SeedAsync",
            json => json["sources"]![2]!["topicId"] = Guid.NewGuid(),
            "[2]"
        );
        Assert.False(await db.NewsTopics.AnyAsync());
        Assert.False(await db.NewsSources.AnyAsync());

        await RejectAsync(
            "SeedData/entertainment.json",
            "EntertainmentSeeder.SeedAsync",
            json => json["horoscopes"]![11]!["text"] = " ",
            "[11]"
        );
        Assert.False(await db.InstallationPhrases.AnyAsync());
        Assert.False(await db.Horoscopes.AnyAsync());
    }

    /// <summary>Проверяет остановку хоста на ошибке в отдельной копии каталога.</summary>
    /// <param name="file">Путь относительно корня приложения.</param>
    /// <param name="operation">Имя обязательного сидера.</param>
    /// <param name="corrupt">Изменение тестовой копии или null для исходного JSON.</param>
    /// <param name="index">Позиция поврежденной записи в диагностике.</param>
    /// <param name="omit">Имя изображения, которое не попадет в копию.</param>
    /// <returns>Задача проверки исключения и журнала запуска.</returns>
    private static async Task RejectAsync(
        string file,
        string operation,
        Action<JsonNode>? corrupt,
        string index,
        string? omit = null)
    {
        var root = Directory.CreateTempSubdirectory("dayinfocus-catalog-").FullName;

        var sourceRoot = Environment.GetEnvironmentVariable("DAYINFOCUS_TEST_CONTENT_ROOT")
            ?? AppContext.BaseDirectory;

        foreach (var folder in new[] { "wwwroot/tarot", "SeedData", "SeedData/tarot" })
        {
            var source = Path.Combine(
                sourceRoot,
                folder
            );
            var destination = Path.Combine(
                root,
                folder
            );
            Directory.CreateDirectory(destination);

            foreach (var path in Directory.EnumerateFiles(source))
            {
                if (Path.GetFileName(path) == omit)
                    continue;

                File.Copy(
                    path,
                    Path.Combine(
                        destination,
                        Path.GetFileName(path)
                    )
                );
            }
        }

        var target = Path.Combine(
            root,
            file
        );
        var json = JsonNode.Parse(await File.ReadAllTextAsync(target))!;
        corrupt?.Invoke(json);
        await File.WriteAllTextAsync(
            target,
            json.ToJsonString()
        );

        await using var api = new TestApi(root);
        var exception = Assert.ThrowsAny<Exception>(() => api.Client());
        Assert.Contains(
            Path.GetFileName(file),
            exception.ToString()
        );
        Assert.Contains(
            index,
            exception.ToString()
        );

        if (omit != null)
            Assert.Contains(
                omit,
                exception.ToString()
            );

        var log = Path.Combine(
            Environment.GetEnvironmentVariable("Logging__File__Directory")!,
            "fail.txt"
        );
        Assert.Single(
            File.ReadLines(log),
            line => line.Contains(operation) && line.Contains("Critical")
        );
    }
}