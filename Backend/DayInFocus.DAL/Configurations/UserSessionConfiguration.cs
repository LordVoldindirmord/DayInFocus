using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class UserSessionConfiguration : IEntityTypeConfiguration<UserSessionEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<UserSessionEntity> builder)
        {
        }
    }
}