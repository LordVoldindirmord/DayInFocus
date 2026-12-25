using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class TarotDrawConfiguration : IEntityTypeConfiguration<TarotDrawEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<TarotDrawEntity> builder)
        {
            
        }
    }
}
