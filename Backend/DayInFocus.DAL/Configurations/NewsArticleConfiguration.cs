using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class NewsArticleConfiguration : IEntityTypeConfiguration<NewsArticleEntity>
    {
        public void Configure(EntityTypeBuilder<NewsArticleEntity> builder)
        {
            builder.HasKey(article => article.Id);

            builder
                .HasIndex(article => new { article.NewsSourceId, article.ExternalKey })
                .IsUnique();

            builder
                .Property(article => article.ExternalKey)
                .IsRequired();

            builder
                .Property(article => article.Title)
                .HasMaxLength(500);

            builder
                .Property(article => article.Url)
                .HasMaxLength(2048);

            builder
                .HasOne(article => article.NewsSource)
                .WithMany(parent => parent.NewsArticles)
                .HasForeignKey(article => article.NewsSourceId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}