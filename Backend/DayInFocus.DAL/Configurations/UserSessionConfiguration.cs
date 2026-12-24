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
            builder.HasKey(session => session.Id);
            builder
                .Property(session => session.Id)
                .ValueGeneratedNever();
            builder
                .Property(session => session.ProtectedTicket)
                .IsRequired();

            builder
                .HasOne<UserEntity>()
                .WithMany()
                .HasForeignKey(session => session.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(session => session.ExpiresAt);
        }
    }
}