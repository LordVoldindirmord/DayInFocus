using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class TarotCardConfiguration : IEntityTypeConfiguration<TarotCardEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<TarotCardEntity> builder)
        {
            
        }
    }
}
