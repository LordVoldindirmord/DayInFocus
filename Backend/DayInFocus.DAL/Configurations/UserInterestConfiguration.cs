using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class UserInterestConfiguration : IEntityTypeConfiguration<UserInterestEntity>
    {
        public void Configure(EntityTypeBuilder<UserInterestEntity> builder)
        {
            builder.HasKey(interest => new { interest.UserId, interest.NewsTopicId });

            builder
                .Property(interest => interest.Weight)
                .HasPrecision(
                    12,
                    6
                );

            builder
                .HasOne(interest => interest.User)
                .WithMany(parent => parent.UserInterests)
                .HasForeignKey(interest => interest.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder
                .HasOne(interest => interest.Topic)
                .WithMany(parent => parent.UserInterests)
                .HasForeignKey(interest => interest.NewsTopicId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}