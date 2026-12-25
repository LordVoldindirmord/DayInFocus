using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class DailyInstallationConfiguration : IEntityTypeConfiguration<DailyInstallationEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<DailyInstallationEntity> builder)
        {
            
        }
    }
}
