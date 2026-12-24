using DayInFocus.Domain.Entity;
using DayInFocus.Domain.Enum;
using DayInFocus.Domain.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class RoleConfiguration : IEntityTypeConfiguration<RoleEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<RoleEntity> builder)
        {
            builder
                .Property(role => role.RoleDescription)
                .IsRequired()
                .HasMaxLength(256);

            builder.HasData(
                CreateRole(UserRole.Admin, "f3bde5fd-e3fe-455b-a3f9-6ce400b19c09", "Администратор DayInFocus"),
                CreateRole(UserRole.Moderator, "d009388b-61b7-4780-8957-3181b06ee075", "Модератор DayInFocus"),
                CreateRole(UserRole.User, "288cbb7c-59d1-4100-a531-ef792afa787b", "Пользователь DayInFocus")
            );
        }

        /// <summary>
        /// Формирует начальную роль для миграций с постоянными значениями ключа и метки версии.
        /// </summary>
        /// <param name="role">Роль из набора приложения.</param>
        /// <param name="id">UUID роли в текстовом виде.</param>
        /// <param name="description">Обязательное описание роли длиной до 256 символов.</param>
        /// <returns>Данные начальной роли.</returns>
        /// <exception cref="FormatException">Идентификатор не имеет формата UUID.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Значению роли не соответствует имя в БД.</exception>
        private static RoleEntity CreateRole(
            UserRole role,
            string id,
            string description)
        {
            var name = role.RoleToDbString();

            return new RoleEntity
            {
                Id = Guid.Parse(id),
                Name = name,
                NormalizedName = name.ToUpperInvariant(),
                RoleDescription = description,
                ConcurrencyStamp = id,
            };
        }
    }
}