using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DayInFocus.DAL.Configurations
{
    public class DiceRollConfiguration : IEntityTypeConfiguration<DiceRollEntity>
    {
        public void Configure(EntityTypeBuilder<DiceRollEntity> builder)
        {
            builder.HasKey(roll => roll.Id);

            builder.ToTable(table => table.HasCheckConstraint(
                "CK_DiceRolls_Value",
                "\"Value\" BETWEEN 1 AND 6"
            ));

            builder
                .HasOne(roll => roll.User)
                .WithMany(parent => parent.DiceRolls)
                .HasForeignKey(roll => roll.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}