using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class RoleConfiguration : IEntityTypeConfiguration<RoleEntity>
    {
        /// <inheritdoc/>
        public void Configure(EntityTypeBuilder<RoleEntity> builder)
        {
            builder
                .Property(role => role.RoleDescription)
                .IsRequired()
                .HasMaxLength(256);
        }
    }
}