using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class NewsSourceConfiguration : IEntityTypeConfiguration<NewsSourceEntity>
    {
        public void Configure(EntityTypeBuilder<NewsSourceEntity> builder)
        {
            builder.HasKey(source => source.Id);

            builder
                .Property(source => source.Name)
                .HasMaxLength(200);

            builder
                .Property(source => source.FeedUrl)
                .HasMaxLength(2048);

            builder
                .HasOne(source => source.Topic)
                .WithMany()
                .HasForeignKey(source => source.NewsTopicId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}