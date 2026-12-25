using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class HabitConfiguration : IEntityTypeConfiguration<HabitEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<HabitEntity> builder)
        {
        }
    }
}