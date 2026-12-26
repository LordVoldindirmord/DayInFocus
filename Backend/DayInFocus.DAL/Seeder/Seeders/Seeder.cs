using DayInFocus.DAL.Seeder.Interfaces;

namespace DayInFocus.DAL.Seeder.Seeders
{
    public class Seeder : ISeeder
    {
        private readonly IRoleSeeder _roleSeeder;

        public Seeder(IRoleSeeder roleSeeder)
        {
            _roleSeeder = roleSeeder;
        }

        /// <inheritdoc/>
        public Task SeedAsync() => _roleSeeder.SeedRoleAsync();
    }
}