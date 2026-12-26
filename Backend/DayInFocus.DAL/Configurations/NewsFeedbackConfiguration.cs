using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class NewsFeedbackConfiguration : IEntityTypeConfiguration<NewsFeedbackEntity>
    {
        public void Configure(EntityTypeBuilder<NewsFeedbackEntity> builder)
        {
            builder.HasKey(feedback => new { feedback.UserId, feedback.NewsArticleId });

            builder
                .HasOne(feedback => feedback.User)
                .WithMany(parent => parent.NewsFeedback)
                .HasForeignKey(feedback => feedback.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder
                .HasOne(feedback => feedback.NewsArticle)
                .WithMany(parent => parent.NewsFeedback)
                .HasForeignKey(feedback => feedback.NewsArticleId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}