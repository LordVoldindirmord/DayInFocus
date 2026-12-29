using System.Collections.Concurrent;
using System.Net;

namespace DayInFocus.Tests;

internal sealed class TestRssHandler : HttpMessageHandler
{
    internal readonly ConcurrentDictionary<string, int> Calls = new();

    internal bool FailCulture { get; set; }

    internal bool Update { get; set; }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var feed = request.RequestUri!.Segments[3];

        Calls.AddOrUpdate(
            feed,
            1,
            (_, count) => count + 1
        );
        await Task.Delay(
            60,
            cancellationToken
        );

        if (feed == "c_physic/" || feed == "c_culture/" && FailCulture)
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);

        var items = feed switch
        {
            "c_science/" => "",
            "c_culture/" => BuildItems(),
            _ => string.Concat(Enumerable.Range(1, 10).Select(i => $"""
                <item><guid>{feed}{i}</guid><title>{feed} {i}</title>
                <link>https://example.org/{feed}{i}</link><pubDate>2026-01-02T12:00:00Z</pubDate></item>
                """)),
        };

        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent($"<rss><channel>{items}</channel></rss>"),
        };
    }

    /// <summary>Создает публикации с датами, без дат, с повторным ключом и с недопустимыми полями.</summary>
    /// <returns>Элементы канала без обертки RSS.</returns>
    private string BuildItems()
    {
        var title = Update ? "Обновление" : "Премьера";
        var longTitle = new string(
            'a',
            510
        );
        var longPath = new string(
            'x',
            2050
        );
        var entries = Enumerable
            .Range(
                1,
                7
            )
            .Select(i => $"""
                <item><guid>article-{i}</guid><title>{title} {i}</title>
                <link>https://example.org/{i}/{Update}</link><pubDate>2026-01-0{i}T12:00:00+03:00</pubDate></item>
                """);

        return string.Concat(entries) + $"""
            <item><title>Без даты</title><link>https://example.org/no-date</link></item>
            <item><title>{longTitle}</title><link>https://example.org/no-date</link></item>
            <item><title>Нет адреса</title></item>
            <item><title>Недопустимый адрес</title><link>file:///local</link></item>
            <item><title>Длинный адрес</title><link>https://example.org/{longPath}</link></item>
            """;
    }
}