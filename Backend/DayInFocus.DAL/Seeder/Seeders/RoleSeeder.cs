using DayInFocus.DAL.Seeder.Interfaces;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.Enum;
using DayInFocus.Domain.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Seeder.Seeders
{
    public class RoleSeeder : IRoleSeeder
    {
        private static readonly Dictionary<string, string> ExpectedRoles = new(StringComparer.Ordinal)
        {
            [UserRole.Admin.RoleToDbString()] = "Администратор DayInFocus",
            [UserRole.User.RoleToDbString()] = "Пользователь DayInFocus",
        };

        private readonly RoleManager<RoleEntity> _roleManager;

        public RoleSeeder(RoleManager<RoleEntity> roleManager)
        {
            _roleManager = roleManager;
        }

        /// <inheritdoc/>
        public async Task SeedRoleAsync()
        {
            var existingNames = await _roleManager.Roles
                .Select(role => role.Name)
                .ToHashSetAsync(StringComparer.Ordinal);

            var extraRoles = existingNames
                .Where(name => name is null || !ExpectedRoles.ContainsKey(name))
                .Select(name => name ?? "<без имени>")
                .ToArray();

            if (extraRoles.Length > 0)
            {
                throw new InvalidOperationException(
                    $"Обнаружены лишние роли в БД: {string.Join(", ", extraRoles)}. " +
                    $"Ожидаемые роли: {string.Join(", ", ExpectedRoles.Keys)}."
                );
            }

            foreach (var (name, description) in ExpectedRoles)
            {
                if (existingNames.Contains(name))
                    continue;

                var result = await _roleManager.CreateAsync(new RoleEntity
                {
                    Name = name,
                    RoleDescription = description,
                });

                if (!result.Succeeded)
                {
                    var errors = result.Errors.Select(error => error.Description);
                    throw new InvalidOperationException($"Не удалось создать роль '{name}': {string.Join("; ", errors)}");
                }
            }
        }
    }
}