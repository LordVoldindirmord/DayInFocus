using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations;

public sealed class HoroscopeConfiguration : IEntityTypeConfiguration<HoroscopeEntity>
{
    /// <inheritdoc/>
    public void Configure(EntityTypeBuilder<HoroscopeEntity> builder)
    {
        builder
            .Property(item => item.Id)
            .ValueGeneratedNever();

        builder
            .Property(item => item.Text)
            .HasMaxLength(2000);
    }
}