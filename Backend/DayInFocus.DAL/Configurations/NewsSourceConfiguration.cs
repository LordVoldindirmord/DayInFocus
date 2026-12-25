using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class NewsSourceConfiguration : IEntityTypeConfiguration<NewsSourceEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<NewsSourceEntity> builder)
        {
        }
    }
}