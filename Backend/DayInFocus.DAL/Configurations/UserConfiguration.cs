using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<UserEntity>
    {
        public void Configure(EntityTypeBuilder<UserEntity> builder)
        {
            builder
                .Property(user => user.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            builder
                .Property(user => user.IsOnboardingCompleted)
                .HasDefaultValue(false);

            // Проверки Identity до INSERT недостаточно при параллельной регистрации.
            builder
                .HasIndex(user => user.NormalizedEmail)
                .IsUnique();

            builder.ToTable(
                "AspNetUsers",
                table => table.HasCheckConstraint(
                    "CK_AspNetUsers_BirthDate_MinimumAge",
                    "\"BirthDate\" IS NULL OR \"BirthDate\" <= CURRENT_DATE - INTERVAL '6 years'"
                )
            );
        }
    }
}