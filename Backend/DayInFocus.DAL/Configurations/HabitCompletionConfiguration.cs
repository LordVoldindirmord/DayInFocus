using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class HabitCompletionConfiguration : IEntityTypeConfiguration<HabitCompletionEntity>
    {
        public void Configure(EntityTypeBuilder<HabitCompletionEntity> builder)
        {
            builder.HasKey(completion => new { completion.HabitId, completion.Date });

            builder
                .HasOne(completion => completion.Habit)
                .WithMany(parent => parent.HabitCompletions)
                .HasForeignKey(completion => completion.HabitId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}