using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class DailyInstallationConfiguration : IEntityTypeConfiguration<DailyInstallationEntity>
    {
        public void Configure(EntityTypeBuilder<DailyInstallationEntity> builder)
        {
            builder.HasKey(installation => new { installation.UserId, installation.Date });

            builder
                .Property(installation => installation.Name)
                .HasMaxLength(100);

            builder
                .Property(installation => installation.Description)
                .HasMaxLength(2000);

            builder
                .HasOne(installation => installation.User)
                .WithMany(parent => parent.DailyInstallations)
                .HasForeignKey(installation => installation.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}