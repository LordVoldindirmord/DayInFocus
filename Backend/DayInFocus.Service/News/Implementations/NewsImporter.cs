using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.DTO.Response.News;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.Enum;
using DayInFocus.Service.News.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Text.Json;

namespace DayInFocus.Service.News.Implementations;

public sealed class NewsImporter(
    IServiceScopeFactory scopes,
    IHttpClientFactory clients,
    TimeProvider clock,
    IConfiguration configuration,
    IHostEnvironment environment,
    ILogger<NewsImporter> logger) : INewsImporter
{
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _locks = new();
    private readonly ConcurrentDictionary<Guid, DateTimeOffset> _failures = new();
    private readonly SemaphoreSlim _downloads = new(3);

    /// <inheritdoc/>
    public async Task<NewsSourceStatusResponse[]> RefreshAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<INewsImportRepository>();
        var sources = await repository.GetSourcesAsync(cancellationToken);

        var tasks = sources.Select(source => RefreshSourceAsync(
            source,
            cancellationToken
        ));

        return await Task.WhenAll(tasks);
    }

    /// <inheritdoc/>
    public async Task<NewsItemResponse[]> GetSamplesAsync(
        Guid sourceId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var path = configuration["News:SampleFile"] ?? "news-sample.json";

        if (string.IsNullOrWhiteSpace(path))
            return [];

        var file = Path.GetFullPath(
            path,
            environment.ContentRootPath
        );

        if (!File.Exists(file))
            return [];

        try
        {
            await using var stream = File.OpenRead(file);
            var samples = await JsonSerializer.DeserializeAsync<NewsItemResponse[]>(
                stream,
                JsonSerializerOptions.Web,
                cancellationToken
            );

            return (samples ?? [])
                .Where(item => item != null && item.SourceId == sourceId && item.Id != Guid.Empty
                    && !string.IsNullOrWhiteSpace(item.Title) && item.Title.Length <= 500
                    && RssReader.IsArticleLink(item.Url))
                .Select(item => item with
                {
                    PublishedAt = item.PublishedAt?.ToUniversalTime(),
                    DataMode = NewsDataMode.Sample,
                    CanRate = false,
                    IsInteresting = null,
                })
                .ToArray();
        }
        catch (Exception ex) when (
            !cancellationToken.IsCancellationRequested
            && (ex is IOException or UnauthorizedAccessException or JsonException))
        {
            logger.LogWarning(
                ex,
                "Не удалось прочитать снимок новостей"
            );

            return [];
        }
    }

    /// <summary>Проверяет свежесть повторно после ожидания параллельного запроса к той же ленте.</summary>
    /// <param name="source">Настройки и последний успешный импорт.</param>
    /// <param name="cancellationToken">Отмена запроса клиента, не считается ошибкой ленты.</param>
    /// <returns>Итоговое состояние источника с временем последнего успеха.</returns>
    /// <exception cref="OperationCanceledException">Клиент отменил запрос.</exception>
    /// <exception cref="Exception">Ошибка чтения или сохранения источника в БД выходит исходным исключением.</exception>
    private async Task<NewsSourceStatusResponse> RefreshSourceAsync(
        NewsSourceEntity source,
        CancellationToken cancellationToken)
    {
        var gate = _locks.GetOrAdd(
            source.Id,
            _ => new SemaphoreSlim(1)
        );
        await gate.WaitAsync(cancellationToken);

        try
        {
            var now = clock.GetUtcNow();

            if (source.LastSuccessfulFetchAt is { } success && now - success < TimeSpan.FromMinutes(15))
                return Status(source);

            if (_failures.TryGetValue(
                source.Id,
                out var failed
            ) && now - failed < TimeSpan.FromMinutes(1))
                return Status(
                    source,
                    false
                );

            await _downloads.WaitAsync(cancellationToken);

            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var repository = scope.ServiceProvider.GetRequiredService<INewsImportRepository>();
                source = await repository.GetSourceAsync(
                    source.Id,
                    cancellationToken
                );

                if (source.LastSuccessfulFetchAt is { } updated && clock.GetUtcNow() - updated < TimeSpan.FromMinutes(15))
                    return Status(source);

                using var client = clients.CreateClient(nameof(NewsImporter));
                NewsArticleEntity[] articles;

                // Сбой загрузки или разбора относится только к конкретной ленте.
                try
                {
                    using var response = await client.GetAsync(
                        source.FeedUrl,
                        cancellationToken
                    );
                    response.EnsureSuccessStatusCode();

                    await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                    articles = await RssReader.ReadAsync(
                        stream,
                        cancellationToken
                    );
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested
                    && ex is HttpRequestException or IOException or InvalidDataException
                        or System.Xml.XmlException or TaskCanceledException or UriFormatException)
                {
                    _failures[source.Id] = clock.GetUtcNow();
                    logger.LogWarning(
                        ex,
                        "Не удалось обновить RSS источника {SourceId} в операции {OperationName}",
                        source.Id,
                        $"{nameof(NewsImporter)}.{nameof(RefreshAsync)}"
                    );

                    return Status(
                        source,
                        false
                    );
                }

                source.LastSuccessfulFetchAt = await repository.SaveAsync(
                    source,
                    articles,
                    clock.GetEventTime(),
                    cancellationToken
                );
                _failures.TryRemove(
                    source.Id,
                    out _
                );

                return Status(source);
            }
            finally
            {
                _downloads.Release();
            }
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Собирает статус без адресов запроса и технических ошибок.</summary>
    /// <param name="source">Источник ленты.</param>
    /// <param name="available">Последняя попытка успешна или данные еще свежие.</param>
    /// <returns>Публичные сведения о доступности источника.</returns>
    private static NewsSourceStatusResponse Status(
        NewsSourceEntity source,
        bool available = true) =>
            new()
            {
                Id = source.Id,
                Name = source.Name,
                TopicId = source.NewsTopicId,
                State = available ? NewsSourceState.Available : NewsSourceState.Unavailable,
                LastSuccessfulFetchAt = source.LastSuccessfulFetchAt,
                Message = available ? null : "Источник временно недоступен. Повторим запрос через минуту.",
            };
}