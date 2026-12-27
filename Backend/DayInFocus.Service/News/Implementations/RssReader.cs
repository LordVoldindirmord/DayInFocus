using DayInFocus.Domain.Entity;
using System.Globalization;
using System.Xml;
using System.Xml.Linq;

namespace DayInFocus.Service.News.Implementations;

internal static class RssReader
{
    internal static async Task<NewsArticleEntity[]> ReadAsync(
        Stream stream,
        CancellationToken cancellationToken)
    {
        using var reader = XmlReader.Create(
            stream,
            new XmlReaderSettings
            {
                Async = true,
                DtdProcessing = DtdProcessing.Prohibit,
                MaxCharactersInDocument = 4 * 1024 * 1024,
            }
        );
        var xml = await XDocument.LoadAsync(
            reader,
            LoadOptions.None,
            cancellationToken
        );
        var channel = xml.Root?.Element("channel");

        if (xml.Root?.Name != "rss" || channel == null)
            throw new InvalidDataException("В ответе отсутствует канал RSS");

        var articles = new Dictionary<string, NewsArticleEntity>(StringComparer.Ordinal);

        foreach (var item in channel.Elements("item"))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var title = item.Element("title")?.Value.Trim();
            var link = item.Element("link")?.Value.Trim();

            if (string.IsNullOrWhiteSpace(title) || !IsArticleLink(link))
                continue;

            var key = item.Element("guid")?.Value.Trim();

            if (string.IsNullOrEmpty(key))
                key = item.Element("id")?.Value.Trim();

            if (string.IsNullOrEmpty(key))
                key = link!;

            var known = DateTimeOffset.TryParse(
                item.Element("pubDate")?.Value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var published
            );

            // Не разделяем суррогатную пару на границе длины заголовка.
            if (title.Length > 500)
                title = title[..(char.IsHighSurrogate(title[499]) ? 499 : 500)];

            articles[key] = new NewsArticleEntity
            {
                Id = Guid.NewGuid(),
                Title = title,
                Url = link!,
                ExternalKey = key,
                PublishedAt = known ? published : null,
            };
        }

        return [.. articles.Values];
    }

    internal static bool IsArticleLink(string? value) =>
        value is { Length: > 0 and <= 2048 } && Uri.TryCreate(
            value,
            UriKind.Absolute,
            out var uri
        ) && uri.Scheme is "http" or "https" && uri.IsWellFormedOriginalString();
}