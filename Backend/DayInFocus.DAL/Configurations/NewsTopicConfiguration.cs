using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class NewsTopicConfiguration : IEntityTypeConfiguration<NewsTopic>
    {
        public void Configure(EntityTypeBuilder<NewsTopic> builder)
        {
            builder.HasKey(topic => topic.Id);

            builder
                .Property(topic => topic.Name)
                .HasMaxLength(100);
        }
    }
}