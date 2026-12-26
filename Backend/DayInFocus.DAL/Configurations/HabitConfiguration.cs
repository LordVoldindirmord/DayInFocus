using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class HabitConfiguration : IEntityTypeConfiguration<HabitEntity>
    {
        public void Configure(EntityTypeBuilder<HabitEntity> builder)
        {
            builder.HasKey(habit => habit.Id);

            builder
                .Property(habit => habit.Name)
                .HasMaxLength(100);

            builder
                .HasOne(habit => habit.User)
                .WithMany(parent => parent.Habits)
                .HasForeignKey(habit => habit.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}