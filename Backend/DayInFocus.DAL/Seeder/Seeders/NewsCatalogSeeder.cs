using DayInFocus.DAL.Interfaces;
using DayInFocus.DAL.Seeder.Interfaces;
using DayInFocus.Domain.InternalModel.Seed;
using Microsoft.AspNetCore.Hosting;

namespace DayInFocus.DAL.Seeder.Seeders;

public sealed class NewsCatalogSeeder(
    ISeedRepository repository,
    IWebHostEnvironment environment) : INewsCatalogSeeder
{
    /// <inheritdoc/>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var catalog = await CatalogFile.ReadAsync<NewsCatalog>(
            environment.ContentRootPath,
            "SeedData/news.json",
            cancellationToken
        );

        var topics = new HashSet<Guid>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        CatalogFile.Validate(
            catalog.Topics,
            "news.json topics",
            topic => topic.Id != Guid.Empty && topics.Add(topic.Id)
                && CatalogFile.IsText(
                    topic.Name,
                    100
                ) && names.Add(topic.Name.Trim())
        );

        var sources = new HashSet<Guid>();
        var addresses = new HashSet<Uri>();
        CatalogFile.Validate(
            catalog.Sources,
            "news.json sources",
            source => source.Id != Guid.Empty && sources.Add(source.Id) && topics.Contains(source.TopicId)
                && CatalogFile.IsText(
                    source.Name,
                    200
                ) && CatalogFile.IsText(
                    source.FeedUrl,
                    2048
                ) && Uri.TryCreate(
                    source.FeedUrl,
                    UriKind.Absolute,
                    out var url
                ) && url.Scheme is "http" or "https" && url.IsWellFormedOriginalString()
                && url.UserInfo.Length == 0 && url.Fragment.Length == 0 && addresses.Add(url)
        );

        await repository.AddCatalogAsync(
            catalog,
            cancellationToken
        );
    }
}