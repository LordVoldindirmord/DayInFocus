using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class NewsArticleConfiguration : IEntityTypeConfiguration<NewsArticleEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<NewsArticleEntity> builder)
        {
        }
    }
}