using DayInFocus.DAL.Seeder.Interfaces;

namespace DayInFocus.DAL.Seeder.Seeders;

public sealed class Seeder(
    ITarotCardSeeder tarot,
    IRoleSeeder roles,
    INewsCatalogSeeder news,
    IEntertainmentSeeder entertainment) : ISeeder
{
    /// <inheritdoc/>
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var operation = $"{nameof(TarotCardSeeder)}.{nameof(tarot.SeedAsync)}";

        try
        {
            await tarot.SeedAsync(cancellationToken);

            operation = $"{nameof(RoleSeeder)}.{nameof(roles.SeedRoleAsync)}";
            await roles.SeedRoleAsync(cancellationToken);

            operation = $"{nameof(NewsCatalogSeeder)}.{nameof(news.SeedAsync)}";
            await news.SeedAsync(cancellationToken);

            operation = $"{nameof(EntertainmentSeeder)}.{nameof(entertainment.SeedAsync)}";
            await entertainment.SeedAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Единственную прикладную запись делает обработчик запуска API.
            exception.Data[nameof(ISeeder)] = operation;
            throw;
        }
    }
}