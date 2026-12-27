using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations;

public sealed class InstallationPhraseConfiguration : IEntityTypeConfiguration<InstallationPhraseEntity>
{
    /// <inheritdoc/>
    public void Configure(EntityTypeBuilder<InstallationPhraseEntity> builder)
    {
        builder
            .Property(item => item.Id)
            .ValueGeneratedNever();

        builder
            .Property(item => item.Name)
            .HasMaxLength(100);

        builder
            .Property(item => item.Description)
            .HasMaxLength(2000);
    }
}