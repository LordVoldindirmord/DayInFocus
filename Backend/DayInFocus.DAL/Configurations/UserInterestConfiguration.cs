using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class UserInterestConfiguration : IEntityTypeConfiguration<UserInterestEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<UserInterestEntity> builder)
        {
            
        }
    }
}
