using DayInFocus.DAL.Interfaces;
using DayInFocus.DAL.Seeder.Interfaces;
using DayInFocus.Domain.InternalModel.Seed;
using Microsoft.AspNetCore.Hosting;

namespace DayInFocus.DAL.Seeder.Seeders;

public sealed class EntertainmentSeeder(
    ISeedRepository repository,
    IWebHostEnvironment environment) : IEntertainmentSeeder
{
    /// <inheritdoc/>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var catalog = await CatalogFile.ReadAsync<EntertainmentCatalog>(
            environment.ContentRootPath,
            "SeedData/entertainment.json",
            cancellationToken
        );

        var ids = new HashSet<int>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        CatalogFile.Validate(
            catalog.Installations,
            "entertainment.json installations",
            item => item.Id > 0 && ids.Add(item.Id)
                && CatalogFile.IsText(
                    item.Name,
                    100
                ) && names.Add(item.Name.Trim()) && CatalogFile.IsText(
                    item.Description,
                    2000
                )
        );

        ids.Clear();
        var texts = new HashSet<string>(StringComparer.Ordinal);
        CatalogFile.Validate(
            catalog.Horoscopes,
            "entertainment.json horoscopes",
            item => item.Id > 0 && ids.Add(item.Id)
                && CatalogFile.IsText(
                    item.Text,
                    2000
                ) && texts.Add(item.Text.Trim())
        );

        await repository.AddEntertainmentAsync(
            catalog,
            cancellationToken
        );
    }
}