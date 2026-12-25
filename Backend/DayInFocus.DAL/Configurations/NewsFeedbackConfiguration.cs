using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class NewsFeedbackConfiguration : IEntityTypeConfiguration<NewsFeedbackEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<NewsFeedbackEntity> builder)
        {
        }
    }
}