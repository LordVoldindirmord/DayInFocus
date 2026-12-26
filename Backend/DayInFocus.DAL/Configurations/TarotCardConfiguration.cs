using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class TarotCardConfiguration : IEntityTypeConfiguration<TarotCardEntity>
    {
        public void Configure(EntityTypeBuilder<TarotCardEntity> builder)
        {
            builder.HasKey(card => card.Id);

            builder
                .Property(card => card.Name)
                .HasMaxLength(100);

            builder
                .Property(card => card.Meaning)
                .HasMaxLength(2000);

            builder
                .Property(card => card.ImageUrl)
                .HasMaxLength(2048);
        }
    }
}