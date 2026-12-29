using DayInFocus.DAL.Context;
using DayInFocus.DAL.Seeder;
using DayInFocus.DAL.Seeder.Interfaces;
using DayInFocus.Domain.InternalModel.Tarot;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Xunit;
using static System.Net.Http.HttpMethod;

namespace DayInFocus.Tests;

public sealed class CabinetTests
{
    private const string Day = "2024-02-29";
    private const string Next = "2024-03-01";
    private const string Culture = "f59034da-758c-4c12-adaa-b25d7c2d7901";
    private const string Sport = "f59034da-758c-4c12-adaa-b25d7c2d7903";
    private const string Birth = "account/profile/birth-date";
    private const string Interests = "account/profile/interests";
    private const string Reset = "news/personalization/reset";
    private const string Daily = "entertainment/daily?date=" + Day;
    private const string Tarot = "entertainment/tarot/last?date=" + Day;
    private const string Draw = "entertainment/tarot/draw";
    private const string Dice = "entertainment/dice/last";
    private const string Roll = "entertainment/dice/roll";
    private const string Habits = "habits?date=" + Day;
    private const string History = "habits/history?from=" + Day + "&to=" + Next;
    private readonly string _password = Environment.GetEnvironmentVariable("DAYINFOCUS_TEST_PASSWORD")
        ?? Guid.NewGuid().ToString("N") + "Aa1!";

    [PostgresFact]
    public async Task CabinetOnFreshDatabase()
    {
        var connection = Environment.GetEnvironmentVariable("DAYINFOCUS_TEST_DB")!;
        var settings = new NpgsqlConnectionStringBuilder(connection);

        Assert.StartsWith(
            "dayinfocus_test",
            settings.Database
        );
        await using var db = new DayInFocusDbContext(new DbContextOptionsBuilder<DayInFocusDbContext>()
            .UseNpgsql(connection)
            .Options);
        await db.Database.OpenConnectionAsync();
        var tables = await db.Database
            .SqlQueryRaw<string>("SELECT tablename FROM pg_tables WHERE schemaname = 'public'")
            .ToArrayAsync();

        Assert.Empty(tables);

        var logDirectory = Directory.CreateTempSubdirectory("dayinfocus-logs-").FullName;
        var previousLogs = Environment.GetEnvironmentVariable("Logging__File__Directory");
        Environment.SetEnvironmentVariable(
            "Logging__File__Directory",
            logDirectory
        );
        var previous = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            connection
        );

        try
        {
            await CatalogStartupTests.CheckAsync(db);

            await using (var api = new TestApi())
            {
                using var a = api.Client();
                using var b = api.Client();
                await CheckAnonymousAsync(a);

                // Обновление прежней колоды из шести карт с исходными ссылками.
                await db.Database.ExecuteSqlRawAsync("""
                    DELETE FROM "TarotCards"
                    WHERE "ImageUrl" NOT IN ('/File/tarot/sun.svg', '/File/tarot/moon.svg', '/File/tarot/world.svg',
                                             '/File/tarot/justice.svg', '/File/tarot/star.svg', '/File/tarot/wheel.svg');
                    UPDATE "TarotCards" SET "ImageUrl" = substr("ImageUrl", 6);
                    """);
                Assert.Equal(
                    6,
                    await db.TarotCards.CountAsync()
                );

                await SeedAsync(api);
                await CheckImagesAsync(
                    api,
                    a,
                    db
                );
                using var privateFile = await a.GetAsync("/SeedData/roles.json");
                Assert.Equal(
                    System.Net.HttpStatusCode.NotFound,
                    privateFile.StatusCode
                );
                await db.Database.ExecuteSqlRawAsync("""
                    UPDATE "AspNetRoles" SET "Id" = gen_random_uuid(), "RoleDescription" = 'Старая роль'
                    WHERE "Name" = 'user';
                    DELETE FROM "AspNetRoles" WHERE "Name" = 'admin';
                    """);

                await Task.WhenAll(
                    SeedAsync(api),
                    SeedAsync(api),
                    RegisterAsync(
                        api,
                        a,
                        "ReaderA"
                    )
                );
                await RegisterAsync(
                    api,
                    b,
                    "ReaderB"
                );
                await CheckProfileAsync(a);
                await CheckHabitsAsync(
                    a,
                    b
                );
                await CheckEmptyCatalogsAsync(
                    api,
                    a,
                    db
                );
                var deckSize = await db.TarotCards.CountAsync();
                await CheckEntertainmentAsync(
                    api,
                    a,
                    b,
                    db
                );
                await CheckNewsAsync(
                    api,
                    a,
                    b,
                    db
                );
                await CheckSeedAsync(
                    api,
                    db,
                    deckSize
                );
            }

            // Новый хост и новое состояние импортера поверх прежней базы.
            await using var restarted = new TestApi();
            using var client = restarted.Client();
            var login = await CallAsync(
                client,
                Post,
                "auth/login",
                new { loginOrEmail = "ReaderA", password = _password }
            );
            Assert.False(login["requiresInterestSelection"]!.GetValue<bool>());
            var day = await CallAsync(
                client,
                Get,
                Habits
            );
            Assert.True(day["habits"]![0]!["isCompleted"]!.GetValue<bool>());
            Assert.NotNull((await CallAsync(
                client,
                Get,
                Tarot
            ))["draw"]);
            Assert.NotNull((await CallAsync(
                client,
                Get,
                Dice
            ))["roll"]);
            var feed = await CallAsync(
                client,
                Get,
                "news"
            );
            Assert.Equal(
                "live",
                feed["items"]![0]!["dataMode"]!.ToString()
            );
            Assert.False(restarted.Rss.Calls.ContainsKey("c_culture/"));
            Assert.Equal(
                "Измененная тема",
                feed["items"]![0]!["topicName"]!.ToString()
            );
            Assert.Equal(
                "Измененный источник",
                feed["items"]![0]!["sourceName"]!.ToString()
            );

            var saved = await CallAsync(
                client,
                Get,
                Daily
            );
            Assert.DoesNotContain(
                "Новая установка",
                saved["installation"]!["description"]!.ToString()
            );
            var fresh = await CallAsync(
                client,
                Get,
                "entertainment/daily?date=2025-01-02"
            );
            Assert.StartsWith(
                "Новая установка",
                fresh["installation"]!["description"]!.ToString()
            );
            Assert.StartsWith(
                "Новый гороскоп",
                fresh["horoscope"]!["text"]!.ToString()
            );
            Assert.True(JsonNode.DeepEquals(
                fresh,
                await CallAsync(
                    client,
                    Get,
                    "entertainment/daily?date=2025-01-02"
                )
            ));

            var ratedInterest = db.UserInterests.Where(interest => interest.Weight != 0 && interest.IsSelected);
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync("20261227115611_AddEntertainmentCatalogs");
            Assert.Equal(0.10m, await ratedInterest.Select(interest => interest.Weight).SingleAsync());

            await migrator.MigrateAsync();
            Assert.Equal(0.02m, await ratedInterest.Select(interest => interest.Weight).SingleAsync());
            Assert.Single(await db.NewsFeedback.AsNoTracking().ToListAsync());

            var errors = File
                .ReadLines(Path.Combine(
                    logDirectory,
                    "fail.txt"
                ))
                .Select(line => JsonNode.Parse(line)!)
                .Where(entry => entry["Source"]?.ToString().StartsWith("DayInFocus") == true)
                .ToArray();

            Assert.Equal(
                2,
                errors.Length
            );
            foreach (var operation in new[] { "NewsService.GetFeedAsync", "NewsService.SetFeedbackAsync" })
            {
                var error = Assert.Single(
                    errors,
                    entry => entry["Message"]!.ToString().Contains(operation)
                );
                Assert.Equal(
                    "Error",
                    error["Level"]!.ToString()
                );
                Assert.Contains(
                    "PostgresException",
                    error["Exception"]!.ToString()
                );
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(
                "Logging__File__Directory",
                previousLogs
            );
            Environment.SetEnvironmentVariable(
                "ConnectionStrings__DefaultConnection",
                previous
            );
        }
    }

    /// <summary>Сверяет весь справочник и обе публичные ссылки каждой карты с исходными файлами.</summary>
    /// <param name="api">Хост с отдельным хранилищем.</param>
    /// <param name="client">Клиент без авторизации.</param>
    /// <param name="db">База, созданная при запуске API.</param>
    /// <returns>Задача проверки JSON, базы, содержимого файлов и типа ответа.</returns>
    private static async Task CheckImagesAsync(
        TestApi api,
        HttpClient client,
        DayInFocusDbContext db)
    {
        var root = Environment.GetEnvironmentVariable("DAYINFOCUS_TEST_CONTENT_ROOT") ?? AppContext.BaseDirectory;
        var json = await File.ReadAllTextAsync(Path.Combine(
            root,
            "wwwroot/tarot/cards.json"
        ));
        var catalog = JsonSerializer.Deserialize<TarotCardDefinition[]>(
            json,
            JsonSerializerOptions.Web
        )!;
        var cards = await db.TarotCards
            .AsNoTracking()
            .ToDictionaryAsync(card => card.Id);

        Assert.Equal(
            catalog.Length,
            cards.Count
        );

        var types = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();

        foreach (var item in catalog)
        {
            var card = cards[item.Id];

            Assert.Equal(
                item.Name,
                card.Name
            );
            Assert.Equal(
                item.Meaning,
                card.Meaning
            );
            Assert.Equal(
                "/File/tarot/" + item.Image,
                card.ImageUrl
            );

            var bytes = await File.ReadAllBytesAsync(Path.Combine(
                root,
                "SeedData/tarot",
                item.Image
            ));
            var urls = new List<string> { card.ImageUrl };
            var legacy = "/tarot/" + item.Image;

            if (item.Image is "sun.svg" or "moon.svg" or "star.svg" or "world.svg" or "wheel.svg" or "justice.svg")
                urls.Add(legacy);

            foreach (var url in urls)
            {
                using var response = await client.GetAsync(url);

                Assert.Equal(
                    System.Net.HttpStatusCode.OK,
                    response.StatusCode
                );
                Assert.Equal(
                    types.Mappings[Path.GetExtension(item.Image)],
                    response.Content.Headers.ContentType?.MediaType
                );
                Assert.Equal(
                    bytes,
                    await response.Content.ReadAsByteArrayAsync()
                );
            }
        }

        var storage = api.Services.GetRequiredService<TarotStorage>();
        await File.WriteAllTextAsync(
            Path.Combine(
                storage.RootPath,
                "probe.txt"
            ),
            "public"
        );

        Assert.Equal(
            "public",
            await client.GetStringAsync("/File/probe.txt")
        );
        Assert.True(JsonNode.DeepEquals(
            JsonNode.Parse(json),
            JsonNode.Parse(await client.GetStringAsync("/tarot/cards.json"))
        ));
    }

    /// <summary>Проверяет защиту до разбора тела и параметров.</summary>
    /// <param name="client">Клиент без cookie.</param>
    /// <returns>Задача проверки всех маршрутов.</returns>
    private static async Task CheckAnonymousAsync(HttpClient client)
    {
        (HttpMethod, string)[] routes =
        [
            (Get, "account/me"), (Get, "account/profile"), (Put, Birth), (Put, Interests),
            (Get, Habits), (Post, "habits"), (Put, $"habits/{Guid.NewGuid()}/completion"), (Get, History),
            (Get, Daily), (Get, Tarot), (Post, Draw), (Get, Dice), (Post, Roll),
            (Get, "news"), (Put, $"news/{Guid.NewGuid()}/feedback"), (Post, Reset),
        ];

        foreach (var (method, route) in routes)
            await CallAsync(
                client,
                method,
                route,
                null,
                401
            );
    }

    /// <summary>Проходит регистрацию и первичный выбор без пароля после подтверждения.</summary>
    /// <param name="api">Хост с перехватом исходящего письма.</param>
    /// <param name="client">Отдельное хранилище cookie.</param>
    /// <param name="login">Логин тестового пользователя.</param>
    /// <returns>Задача проверки входа.</returns>
    private async Task RegisterAsync(
        TestApi api,
        HttpClient client,
        string login)
    {
        await CallAsync(
            client,
            Post,
            "auth/register",
            new
            {
                login,
                email = login + "@example.org",
                password = _password,
                confirmPassword = _password,
            }
        );
        var result = await CallAsync(
            client,
            Post,
            "auth/confirm-email",
            api.Mailbox.Confirmation
        );
        Assert.True(result["requiresInterestSelection"]!.GetValue<bool>());
        Assert.Equal(
            11,
            result["topics"]!.AsArray().Count
        );
        await CallAsync(
            client,
            Get,
            "account/me",
            null,
            401
        );

        var onboardingToken = result["onboardingToken"]!.ToString();
        await CallAsync(
            client,
            Post,
            "auth/complete-onboarding",
            new { onboardingToken, topicIds = Array.Empty<Guid>() },
            400
        );
        await CallAsync(
            client,
            Post,
            "auth/complete-onboarding",
            new { onboardingToken, topicIds = new[] { Culture, Culture } },
            400
        );
        await CallAsync(
            client,
            Get,
            "account/me",
            null,
            401
        );
        await CallAsync(
            client,
            Post,
            "auth/complete-onboarding",
            new { onboardingToken, topicIds = new[] { Culture } }
        );

        var me = await CallAsync(
            client,
            Get,
            "account/me"
        );
        Assert.Equal(
            login,
            me["userName"]!.ToString()
        );
        Assert.Equal(
            "user",
            me["role"]!.ToString()
        );
    }

    /// <summary>Проверяет UTC, границы возраста и строгие форматы.</summary>
    /// <param name="a">Вошедший пользователь.</param>
    /// <returns>Задача проверки профиля.</returns>
    private static async Task CheckProfileAsync(HttpClient a)
    {
        var initial = await CallAsync(
            a,
            Get,
            "account/profile"
        );
        Assert.Null(initial["birthDate"]);
        Assert.Null(initial["age"]);
        Assert.Null(initial["zodiacSign"]);
        Assert.Null((await CallAsync(
            a,
            Get,
            Daily
        ))["horoscope"]);

        var cutoff = DateOnly.FromDateTime(DateTime.UtcNow).AddYears(-6);
        await CallAsync(
            a,
            Put,
            Birth,
            new { },
            400
        );
        foreach (var birthDate in new[] { "29.02.2020", "2024-02-30", "2020-2-2", "9999-12-31", cutoff.AddDays(1).ToString("yyyy-MM-dd") })
            await CallAsync(
                a,
                Put,
                Birth,
                new { birthDate },
                400
            );

        var profile = await CallAsync(
            a,
            Put,
            Birth,
            new { birthDate = cutoff }
        );
        Assert.Equal(
            6,
            profile["age"]!.GetValue<int>()
        );
        profile = await CallAsync(
            a,
            Put,
            Birth,
            new { birthDate = "2000-02-29" }
        );
        Assert.Equal(
            "pisces",
            profile["zodiacSign"]!.ToString()
        );

        foreach (var topicIds in new[] { Array.Empty<string>(), [Culture, Culture], [Guid.Empty.ToString()], [Culture, Guid.NewGuid().ToString()] })
            await CallAsync(
                a,
                Put,
                Interests,
                new { topicIds },
                400
            );
    }

    /// <summary>Проверяет границы истории, изоляцию и конкурентные отметки.</summary>
    /// <param name="a">Владелец.</param>
    /// <param name="b">Второй пользователь.</param>
    /// <returns>Задача проверки привычек.</returns>
    private static async Task CheckHabitsAsync(
        HttpClient a,
        HttpClient b)
    {
        foreach (var date in new[] { "", "29.02.2024", "2024-2-29", "2024-02-30", Day + "&date=" + Day })
            await CallAsync(
                a,
                Get,
                "habits?date=" + date,
                null,
                400
            );

        await CallAsync(
            a,
            Get,
            "habits",
            null,
            400
        );
        await CallAsync(
            a,
            Get,
            "habits?date=0001-01-01"
        );
        await CallAsync(
            a,
            Get,
            "habits?date=9999-12-31"
        );
        await CallAsync(
            a,
            Get,
            "habits/history?from=2024-01-01&to=2024-12-31"
        );
        await CallAsync(
            a,
            Get,
            "habits/history?from=2024-01-01&to=2025-01-01",
            null,
            400
        );
        await CallAsync(
            a,
            Get,
            $"habits/history?from={Next}&to={Day}",
            null,
            400
        );
        await CallAsync(
            a,
            Post,
            "habits",
            new { name = "  " },
            400
        );
        await CallAsync(
            a,
            Post,
            "habits",
            new { name = new string(
                'a',
                101
            ) },
            400
        );

        var habit = await CallAsync(
            a,
            Post,
            "habits",
            new { name = "  Бег  " },
            201
        );
        Assert.Equal(
            "Бег",
            habit["name"]!.ToString()
        );
        var route = $"habits/{habit["id"]}/completion";
        var mark = new { date = Day, isCompleted = true };
        await CallAsync(
            a,
            Put,
            route,
            new { date = Day },
            400
        );
        await CallAsync(
            a,
            Put,
            $"habits/{Guid.Empty}/completion",
            mark,
            400
        );
        await CallAsync(
            a,
            Put,
            $"habits/{Guid.NewGuid()}/completion",
            mark,
            404
        );
        await CallAsync(
            b,
            Put,
            route,
            mark,
            404
        );
        Assert.Empty((await CallAsync(
            b,
            Get,
            Habits
        ))["habits"]!.AsArray());
        await Task.WhenAll(Enumerable.Range(
            0,
            10
        ).Select(_ => CallAsync(
            a,
            Put,
            route,
            mark
        )));
        await CallAsync(
            a,
            Put,
            route,
            new { date = Next, isCompleted = true }
        );
        var history = await CallAsync(
            a,
            Get,
            History
        );
        Assert.Equal(
            2,
            history["completions"]!.AsArray().Count
        );
        Assert.Equal(
            Day,
            history["completions"]![0]!["date"]!.ToString()
        );

        for (var i = 0; i < 2; i++)
            await CallAsync(
                a,
                Put,
                route,
                new { date = Next, isCompleted = false }
            );

        Assert.Single((await CallAsync(
            a,
            Get,
            History
        ))["completions"]!.AsArray());
    }

    /// <summary>Проверяет устойчивость результатов и повторные действия.</summary>
    /// <param name="api">Хост для повторного заполнения справочника.</param>
    /// <param name="a">Владелец результатов.</param>
    /// <param name="b">Независимый аккаунт.</param>
    /// <param name="db">Отдельная тестовая база.</param>
    /// <returns>Задача проверки развлечений.</returns>
    private static async Task CheckEntertainmentAsync(
        TestApi api,
        HttpClient a,
        HttpClient b,
        DayInFocusDbContext db)
    {
        await CallAsync(
            a,
            Get,
            Daily + "0",
            null,
            400
        );
        var daily = await Task.WhenAll(Enumerable.Range(
            0,
            8
        ).Select(_ => CallAsync(
            a,
            Get,
            "entertainment/daily?date=" + Next
        )));
        Assert.Single(daily.Select(item => item.ToJsonString()).Distinct());
        var previous = await CallAsync(
            a,
            Get,
            Daily
        );
        Assert.NotEqual(
            previous["horoscope"]!["text"]!.ToString(),
            daily[0]["horoscope"]!["text"]!.ToString()
        );
        Assert.Equal(
            "pisces",
            daily[0]["horoscope"]!["zodiacSign"]!.ToString()
        );
        Assert.Null((await CallAsync(
            b,
            Get,
            Daily
        ))["horoscope"]);
        Assert.Null((await CallAsync(
            a,
            Get,
            Tarot
        ))["draw"]);
        Assert.Null((await CallAsync(
            a,
            Get,
            Dice
        ))["roll"]);
        await CallAsync(
            a,
            Post,
            Draw,
            new { },
            400
        );
        await db.TarotCards.ExecuteDeleteAsync();
        await CallAsync(
            a,
            Post,
            Draw,
            new { date = Day },
            409
        );

        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider
            .GetRequiredService<ITarotCardSeeder>()
            .SeedAsync();

        Assert.True(await db.TarotCards.CountAsync() >= 3);
        await db.Database.ExecuteSqlRawAsync("""DELETE FROM "TarotCards" WHERE "ImageUrl" <> '/File/tarot/sun.svg'""");

        await db.Database.ExecuteSqlRawAsync("""UPDATE "TarotCards" SET "Meaning" = 'Толкование из БД'""");
        var savedCard = await db.TarotCards
            .AsNoTracking()
            .SingleAsync();

        for (var i = 0; i < 2; i++)
        {
            var draw = await CallAsync(
                a,
                Post,
                Draw,
                new { date = Day },
                201
            );
            var card = draw["card"]!;

            Assert.Equal(
                savedCard.Id,
                card["id"]!.GetValue<Guid>()
            );
            Assert.Equal(
                savedCard.Name,
                card["name"]!.ToString()
            );
            Assert.Equal(
                savedCard.Meaning,
                card["meaning"]!.ToString()
            );
            Assert.Equal(
                savedCard.ImageUrl,
                card["imageUrl"]!.ToString()
            );

            var roll = await CallAsync(
                a,
                Post,
                Roll,
                null,
                201
            );
            Assert.True(JsonNode.DeepEquals(
                draw,
                (await CallAsync(
                    a,
                    Get,
                    Tarot
                ))["draw"]
            ));
            Assert.True(JsonNode.DeepEquals(
                roll,
                (await CallAsync(
                    a,
                    Get,
                    Dice
                ))["roll"]
            ));
            Assert.InRange(
                roll["value"]!.GetValue<int>(),
                1,
                6
            );
            Assert.True(draw["isEntertainment"]!.GetValue<bool>());
        }

        Assert.Null((await CallAsync(
            a,
            Get,
            "entertainment/tarot/last?date=" + Next
        ))["draw"]);
        Assert.Null((await CallAsync(
            b,
            Get,
            Dice
        ))["roll"]);
        Assert.Equal(
            2,
            await db.TarotDraws.CountAsync()
        );
        Assert.Equal(
            2,
            await db.DiceRolls.CountAsync()
        );
        await Task.WhenAll(Enumerable.Range(
            0,
            6
        ).Select(_ => CallAsync(
            a,
            Post,
            Roll,
            null,
            201
        )));
        await Task.WhenAll(Enumerable.Range(
            0,
            6
        ).Select(_ => CallAsync(
            a,
            Post,
            Draw,
            new { date = Day },
            201
        )));
        Assert.Equal(
            8,
            await db.DiceRolls.CountAsync()
        );
        Assert.Equal(
            8,
            await db.TarotDraws.CountAsync()
        );
    }

    /// <summary>Проверяет решения импортера, ранжирование, гонки и откат при отказе записи веса.</summary>
    /// <param name="api">Хост с управляемыми лентами.</param>
    /// <param name="a">Владелец оценок.</param>
    /// <param name="b">Независимый аккаунт.</param>
    /// <param name="db">Соединение для проверки сохраненного состояния.</param>
    /// <returns>Задача проверки новостей.</returns>
    private static async Task CheckNewsAsync(
        TestApi api,
        HttpClient a,
        HttpClient b,
        DayInFocusDbContext db)
    {
        await CallAsync(
            a,
            Get,
            "news?limit=0",
            null,
            400
        );
        await CallAsync(
            a,
            Get,
            "news?limit=51",
            null,
            400
        );
        var feeds = await Task.WhenAll(Enumerable.Range(
            0,
            6
        ).Select(_ => CallAsync(
            a,
            Get,
            "news"
        )));
        Assert.Equal(
            11,
            api.Rss.Calls.Count
        );
        Assert.All(
            api.Rss.Calls.Values,
            count => Assert.Equal(
                1,
                count
            )
        );
        var feed = feeds[0];
        var sources = feed["sources"]!.AsArray();
        Assert.Equal(
            10,
            sources.Count(s => s!["state"]!.ToString() == "available")
        );
        var items = feed["items"]!.AsArray();
        Assert.Equal(
            50,
            items.Count
        );
        Assert.Equal(10, items.Take(10).Select(item => item!["topicId"]!.ToString()).Distinct().Count());
        var cultureItems = items.Where(item => item!["topicId"]!.ToString() == Culture).ToArray();
        Assert.True(cultureItems.Length > items.Count(item => item!["topicName"]!.ToString() == "Транспорт"));
        var longTitle = await db.NewsArticles.SingleAsync(article => article.Title.Length == 500);
        Assert.Null(longTitle.PublishedAt);
        var sample = items.First(item => item!["dataMode"]!.ToString() == "sample")!;
        Assert.False(sample["canRate"]!.GetValue<bool>());
        Assert.Null(sample["isInteresting"]);
        var first = items[0]!;
        Assert.Equal(
            "Премьера 7",
            first["title"]!.ToString()
        );
        Assert.Equal(
            0.60m,
            first["reason"]!["score"]!.GetValue<decimal>()
        );
        Assert.False(string.IsNullOrEmpty(first["reason"]!["summary"]!.ToString()));
        var route = $"news/{first["id"]}/feedback";
        var yes = new { isInteresting = true };
        var no = new { isInteresting = false };

        await CallAsync(
            a,
            Put,
            $"news/{sample["id"]}/feedback",
            yes,
            404
        );
        await CallAsync(
            a,
            Put,
            $"news/{Guid.Empty}/feedback",
            yes,
            400
        );
        await CallAsync(
            a,
            Put,
            route,
            new { },
            400
        );
        var rated = await CallAsync(
            a,
            Put,
            route,
            yes
        );
        Assert.Equal(
            0.02m,
            rated["topic"]!["feedbackWeight"]!.GetValue<decimal>()
        );
        Assert.Null((await CallAsync(
            b,
            Get,
            "news"
        ))["items"]![0]!["isInteresting"]);

        api.Rss.Update = true;
        await ExpireAsync(db);
        // Первые статьи уже обновлены, когда седьмая нарушает ограничение.
        var lastFetch = await db.NewsSources
            .Where(item => item.NewsTopicId == Guid.Parse(Culture))
            .Select(item => item.LastSuccessfulFetchAt)
            .SingleAsync();

        await db.Database.ExecuteSqlRawAsync("""
            ALTER TABLE "NewsArticles" ADD CONSTRAINT test_import CHECK ("Title" <> 'Обновление 7')
            """);
        await CallAsync(
            a,
            Get,
            "news",
            null,
            500
        );
        Assert.False(await db.NewsArticles.AnyAsync(item => item.Title.StartsWith("Обновление")));
        Assert.Equal(
            lastFetch,
            await db.NewsSources
                .Where(item => item.NewsTopicId == Guid.Parse(Culture))
                .Select(item => item.LastSuccessfulFetchAt)
                .SingleAsync()
        );
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "NewsArticles" DROP CONSTRAINT test_import""");

        var updated = (await CallAsync(
            a,
            Get,
            "news"
        ))["items"]![0]!;
        Assert.Equal(
            first["id"]!.ToString(),
            updated["id"]!.ToString()
        );
        Assert.Equal(
            "Обновление 7",
            updated["title"]!.ToString()
        );
        Assert.True(updated["isInteresting"]!.GetValue<bool>());
        api.Rss.FailCulture = true;
        await ExpireAsync(db);
        var cached = await CallAsync(
            a,
            Get,
            "news"
        );
        Assert.Equal(
            "cached",
            cached["items"]![0]!["dataMode"]!.ToString()
        );
        Assert.NotNull(cached["sources"]!.AsArray().Single(s => s!["topicId"]!.ToString() == Culture)!["lastSuccessfulFetchAt"]);

        var negative = await CallAsync(
            a,
            Put,
            route,
            no
        );
        Assert.Equal(
            -0.02m,
            negative["topic"]!["feedbackWeight"]!.GetValue<decimal>()
        );
        await CallAsync(
            a,
            Put,
            Interests,
            new { topicIds = new[] { Sport } }
        );
        var reordered = await CallAsync(
            a,
            Get,
            "news?limit=1"
        );
        Assert.Equal(
            Sport,
            reordered["items"]![0]!["topicId"]!.ToString()
        );
        var withoutCultureInterest = (await CallAsync(
            a,
            Get,
            "news"
        ))["items"]!.AsArray();
        var signals = withoutCultureInterest.First(item => item!["topicId"]!.ToString() == Culture)!["reason"]!;
        Assert.Equal(
            -0.02m,
            signals["score"]!.GetValue<decimal>()
        );
        Assert.Equal(
            0m,
            signals["interestBonus"]!.GetValue<decimal>()
        );

        foreach (var direction in new[] { true, false })
        {
            await Task.WhenAll(cultureItems.Select(item =>
                CallAsync(
                    a,
                    Put,
                    $"news/{item!["id"]}/feedback",
                    new { isInteresting = direction }
                )));
            var repeated = await CallAsync(
                a,
                Put,
                route,
                new { isInteresting = direction }
            );
            Assert.Equal(
                (direction ? 0.02m : -0.02m) * cultureItems.Length,
                repeated["topic"]!["feedbackWeight"]!.GetValue<decimal>()
            );
        }

        await CallAsync(
            a,
            Post,
            Reset
        );
        Assert.Empty(await db.NewsFeedback.ToListAsync());
        Assert.Equal(
            Sport,
            (await CallAsync(
                a,
                Get,
                "news"
            ))["items"]![0]!["topicId"]!.ToString()
        );

        // Тестовая БД изначально пуста. CHECK ломает вторую команду после вставки оценки.
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "UserInterests" ADD CONSTRAINT test_failure CHECK ("Weight" = 0)""");
        await CallAsync(
            a,
            Put,
            route,
            yes,
            500
        );
        Assert.Empty(await db.NewsFeedback.ToListAsync());
        Assert.False(await db.UserInterests.AnyAsync(i => i.Weight != 0));
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "UserInterests" DROP CONSTRAINT test_failure""");

        await Task.WhenAll(
            CallAsync(
                a,
                Put,
                route,
                yes
            ),
            CallAsync(
                a,
                Put,
                Interests,
                new { topicIds = new[] { Culture } }
            )
        );
        var reason = (await CallAsync(
            a,
            Get,
            "news"
        ))["items"]![0]!["reason"]!;
        Assert.Equal(
            0.62m,
            reason["score"]!.GetValue<decimal>()
        );
        await Task.WhenAll(Enumerable.Range(
            0,
            10
        ).Select(i =>
            i % 2 == 0 ? CallAsync(
                a,
                Post,
                Reset
            ) : CallAsync(
                a,
                Put,
                route,
                yes
            )));
        var last = (await CallAsync(
            a,
            Get,
            "news"
        ))["items"]![0]!;
        Assert.Equal(
            last["isInteresting"] == null ? 0m : 0.02m,
            last["reason"]!["feedbackWeight"]!.GetValue<decimal>()
        );
        Assert.Equal(
            4,
            api.Rss.Calls["c_culture/"]
        );
        await CallAsync(
            a,
            Put,
            route,
            yes
        );

        // Перезапуск должен учитывать еще свежую метку без повторного HTTP-запроса.
        await db.Database.ExecuteSqlRawAsync("""UPDATE "NewsSources" SET "LastSuccessfulFetchAt" = CURRENT_TIMESTAMP WHERE "FeedUrl" LIKE '%c_culture%'""");
    }

    /// <summary>Имитирует истечение срока свежести одной ленты.</summary>
    /// <param name="db">Тестовый контекст.</param>
    /// <returns>Задача обновления временной метки.</returns>
    private static Task ExpireAsync(DayInFocusDbContext db) =>
        db.Database.ExecuteSqlRawAsync("""UPDATE "NewsSources" SET "LastSuccessfulFetchAt" = CURRENT_TIMESTAMP - INTERVAL '16 minutes' WHERE "FeedUrl" LIKE '%c_culture%'""");

    /// <summary>Выполняет независимый запуск сидеров со своим контекстом.</summary>
    /// <param name="api">Хост теста.</param>
    /// <returns>Задача заполнения.</returns>
    private static async Task SeedAsync(TestApi api)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<ISeeder>();

        await seeder.SeedAsync();
    }

    /// <summary>Проверяет выдачу сохраненной установки и отсутствие записи при пустом каталоге.</summary>
    /// <param name="api">Хост теста.</param>
    /// <param name="client">Пользователь с датой рождения.</param>
    /// <param name="db">Тестовый контекст.</param>
    /// <returns>Задача проверки и восстановления каталогов.</returns>
    private static async Task CheckEmptyCatalogsAsync(
        TestApi api,
        HttpClient client,
        DayInFocusDbContext db)
    {
        const string route = "entertainment/daily?date=" + Next;
        await db.InstallationPhrases.ExecuteDeleteAsync();
        await CallAsync(
            client,
            Get,
            Daily
        );
        await CallAsync(
            client,
            Get,
            route,
            null,
            409
        );
        await SeedAsync(api);

        await db.Horoscopes.ExecuteDeleteAsync();
        await CallAsync(
            client,
            Get,
            route,
            null,
            409
        );
        Assert.Equal(
            1,
            await db.DailyInstallations.CountAsync()
        );
        await SeedAsync(api);
    }

    /// <summary>Имитирует частичное заполнение и параллельный запуск сидеров.</summary>
    /// <param name="api">Хост приложения.</param>
    /// <param name="db">Тестовый контекст.</param>
    /// <returns>Задача сверки истории, справочников и пользовательских настроек.</returns>
    /// <param name="count">Размер полного каталога.</param>
    private static async Task CheckSeedAsync(
        TestApi api,
        DayInFocusDbContext db,
        int count)
    {
        // Существующую ленту нельзя перепривязать даже при несовпадении каталога с БД.
        await db.Database.ExecuteSqlRawAsync("""
            UPDATE "NewsSources" SET "NewsTopicId" = (SELECT "Id" FROM "NewsTopics" WHERE "Name" = 'Спорт')
            WHERE "FeedUrl" LIKE '%c_science%'
            """);
        var mismatch = await Assert.ThrowsAsync<InvalidOperationException>(() => SeedAsync(api));
        Assert.Contains(
            "news.json",
            mismatch.Message
        );
        Assert.Equal(
            2,
            await db.NewsSources.CountAsync(source => source.NewsTopicId == Guid.Parse(Sport))
        );
        await db.Database.ExecuteSqlRawAsync("""
            DELETE FROM "TarotCards" WHERE "Id" NOT IN (SELECT "TarotCardId" FROM "TarotDraws");
            UPDATE "TarotCards" SET "Name" = 'Существующая карта', "ImageUrl" = substr("ImageUrl", 6);
            DELETE FROM "UserInterests" WHERE "Weight" = 0 AND NOT "IsSelected";
            DELETE FROM "NewsSources" WHERE "FeedUrl" LIKE '%c_science%';
            DELETE FROM "NewsTopics" WHERE "Id" NOT IN (SELECT "NewsTopicId" FROM "NewsSources");
            UPDATE "NewsTopics" SET "Name" = 'Измененная тема' WHERE "Name" = 'Культура';
            UPDATE "NewsSources" SET "Name" = 'Измененный источник' WHERE "FeedUrl" LIKE '%c_culture%';
            DELETE FROM "InstallationPhrases" WHERE "Id" = 1;
            DELETE FROM "Horoscopes" WHERE "Id" = 12;
            UPDATE "InstallationPhrases" SET "Description" = 'Правка' WHERE "Id" = 2;
            UPDATE "Horoscopes" SET "Text" = 'Правка' WHERE "Id" = 2;
            DELETE FROM "AspNetRoles" WHERE "Name" = 'admin';
            """);
        Assert.True(await db.TarotCards.CountAsync() < count);
        await Task.WhenAll(Enumerable
            .Range(
                0,
                4
            )
            .Select(_ => SeedAsync(api)));

        Assert.True(await db.TarotDraws.AllAsync(draw =>
            draw.TarotCard.Meaning == "Толкование из БД" && draw.TarotCard.ImageUrl.StartsWith("/File/tarot/")));

        await db.Database.ExecuteSqlRawAsync("""
            UPDATE "TarotCards" SET "ImageUrl" = CASE
                WHEN "ImageUrl" = '/File/tarot/moon.svg' THEN '/tarot/sun.svg'
                ELSE '/custom/card.png' END;
            """);
        await SeedAsync(api);

        Assert.Equal(
            count - 1,
            await db.TarotCards.CountAsync(card => card.ImageUrl == "/custom/card.png")
        );
        Assert.Equal(
            1,
            await db.TarotCards.CountAsync(card => card.ImageUrl == "/tarot/sun.svg")
        );
        Assert.Equal(
            2,
            await db.Roles.CountAsync()
        );
        var userRole = await db.Roles.SingleAsync(role => role.RoleDescription == "Старая роль");
        Assert.Equal(
            2,
            await db.UserRoles.CountAsync(entry => entry.RoleId == userRole.Id)
        );
        Assert.Equal(
            12,
            await db.InstallationPhrases.CountAsync()
        );
        Assert.Equal(
            12,
            await db.Horoscopes.CountAsync()
        );
        Assert.True(await db.InstallationPhrases.AnyAsync(item => item.Id == 2 && item.Description == "Правка"));
        Assert.True(await db.Horoscopes.AnyAsync(item => item.Id == 2 && item.Text == "Правка"));

        await db.Database.ExecuteSqlRawAsync("""
            UPDATE "InstallationPhrases" SET "Description" = 'Новая установка ' || "Id";
            UPDATE "Horoscopes" SET "Text" = 'Новый гороскоп ' || "Id";
            """);

        Assert.Equal(
            count,
            await db.TarotCards.CountAsync()
        );
        Assert.Equal(
            8,
            await db.TarotDraws.CountAsync(d => d.TarotCard.Name == "Существующая карта")
        );
        Assert.Equal(
            22,
            await db.UserInterests.CountAsync()
        );
        Assert.Equal(
            1,
            await db.UserInterests.CountAsync(i => i.IsSelected && i.Weight == 0.02m)
        );
        Assert.Equal(
            20,
            await db.UserInterests.CountAsync(item => !item.IsSelected && item.Weight == 0)
        );
        Assert.Equal(
            11,
            await db.NewsSources.CountAsync()
        );
    }

    /// <summary>Выполняет HTTP-запрос через настоящий конвейер MVC и проверяет оболочку.</summary>
    /// <param name="client">Клиент с собственным набором cookie.</param>
    /// <param name="method">Метод HTTP.</param>
    /// <param name="route">Относительный маршрут от /api/.</param>
    /// <param name="body">Объект JSON или отсутствие тела.</param>
    /// <param name="expected">Ожидаемый код HTTP.</param>
    /// <returns>Поле data при успехе, пустой объект при ошибке.</returns>
    private static async Task<JsonNode> CallAsync(
        HttpClient client,
        HttpMethod method,
        string route,
        object? body = null,
        int expected = 200)
    {
        using var request = new HttpRequestMessage(
            method,
            route
        )
        {
            Content = body == null ? null : JsonContent.Create(body),
        };
        using var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();

        Assert.True(
            (int)response.StatusCode == expected,
            $"{method} {route}: {response.StatusCode}, ожидался {expected}"
        );
        if (expected == 401)
            return new JsonObject();

        var json = JsonNode.Parse(text)!.AsObject();
        Assert.True(json.ContainsKey("data"));
        Assert.False(string.IsNullOrWhiteSpace(json["description"]?.ToString()));
        Assert.Equal(
            expected is 200 or 201,
            json["isSuccess"]!.GetValue<bool>()
        );

        if (expected == 500)
        {
            Assert.Null(json["data"]);
            Assert.Equal(
                "Не удалось выполнить операцию",
                json["description"]!.ToString()
            );
            Assert.Equal(
                3,
                json.Count
            );
        }

        return json["data"] ?? new JsonObject();
    }
}