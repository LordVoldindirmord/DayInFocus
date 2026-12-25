using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class HabitCompletionConfiguration : IEntityTypeConfiguration<HabitCompletionEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<HabitCompletionEntity> builder)
        {
        }
    }
}