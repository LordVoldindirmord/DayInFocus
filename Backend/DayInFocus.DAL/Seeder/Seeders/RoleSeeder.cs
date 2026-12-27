using DayInFocus.DAL.Interfaces;
using DayInFocus.DAL.Seeder.Interfaces;
using DayInFocus.Domain.Enum;
using DayInFocus.Domain.Extensions;
using DayInFocus.Domain.InternalModel.Seed;
using Microsoft.AspNetCore.Hosting;

namespace DayInFocus.DAL.Seeder.Seeders;

public sealed class RoleSeeder(
    ISeedRepository repository,
    IWebHostEnvironment environment) : IRoleSeeder
{
    /// <inheritdoc/>
    public async Task SeedRoleAsync(CancellationToken cancellationToken = default)
    {
        var catalog = await CatalogFile.ReadAsync<RoleDefinition[]>(
            environment.ContentRootPath,
            "SeedData/roles.json",
            cancellationToken
        );

        var requiredNames = Enum
            .GetValues<UserRole>()
            .Select(role => role.RoleToDbString())
            .ToHashSet(StringComparer.Ordinal);
        var ids = new HashSet<Guid>();

        CatalogFile.Validate(
            catalog,
            "roles.json",
            role => role.Id != Guid.Empty && ids.Add(role.Id) && requiredNames.Remove(role.Name)
                && CatalogFile.IsText(
                    role.Description,
                    256
                )
        );

        if (requiredNames.Count > 0)
            throw new InvalidDataException($"roles.json, отсутствует роль {requiredNames.First()}");

        await repository.EnsureRolesAsync(
            catalog,
            cancellationToken
        );
    }
}