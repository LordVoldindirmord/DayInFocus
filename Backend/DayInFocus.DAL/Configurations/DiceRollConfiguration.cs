using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class DiceRollConfiguration : IEntityTypeConfiguration<DiceRollEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<DiceRollEntity> builder)
        {
            
        }
    }
}
