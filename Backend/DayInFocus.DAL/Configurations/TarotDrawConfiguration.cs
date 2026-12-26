using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class TarotDrawConfiguration : IEntityTypeConfiguration<TarotDrawEntity>
    {
        public void Configure(EntityTypeBuilder<TarotDrawEntity> builder)
        {
            builder.HasKey(draw => draw.Id);

            builder
                .HasOne(draw => draw.User)
                .WithMany(parent => parent.TarotDraws)
                .HasForeignKey(draw => draw.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder
                .HasOne(draw => draw.TarotCard)
                .WithMany(parent => parent.Draws)
                .HasForeignKey(draw => draw.TarotCardId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}