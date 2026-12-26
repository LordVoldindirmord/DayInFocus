using DayInFocus.DAL.Context;
using DayInFocus.DAL.Seeder.Interfaces;
using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Seeder.Seeders
{
    public class Seeder : ISeeder
    {
        private readonly IRoleSeeder _roleSeeder;
        private readonly DayInFocusDbContext _context;

        public Seeder(
            IRoleSeeder roleSeeder,
            DayInFocusDbContext context)
        {
            _roleSeeder = roleSeeder;
            _context = context;
        }

        /// <inheritdoc/>
        public async Task SeedAsync()
        {
            await _roleSeeder.SeedRoleAsync();

            if (await _context.NewsTopics.AnyAsync())
                return;

            _context.NewsTopics.AddRange(
                new NewsTopic { Name = "Культура" },
                new NewsTopic { Name = "Наука и образование" },
                new NewsTopic { Name = "Спорт" }
            );
            await _context.SaveChangesAsync();
        }
    }
}