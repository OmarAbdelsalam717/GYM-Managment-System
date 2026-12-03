using GYM.DAL.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GYM.DAL.Data.Configurations
{
    public class GymUserConfiguration : IEntityTypeConfiguration<GymUser>
    {
        public void Configure(EntityTypeBuilder<GymUser> builder)
        {
            builder.UseTptMappingStrategy();

            builder.HasKey(u => u.Id);

            builder.Property(u => u.Name)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(100);

            builder.HasIndex(u => u.Email)
                .IsUnique();

            builder.Property(u => u.Phone)
                .IsRequired()
                .HasMaxLength(11);

            builder.HasIndex(u => u.Phone)
                .IsUnique();

            builder.ToTable(t =>
            {
                t.HasCheckConstraint("CK_GymUser_Phone", "[Phone] LIKE '01[0125][0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'");
            });

            builder.OwnsOne(u => u.Address, a =>
            {
                a.Property(p => p.BuildingNumber)
                    .IsRequired();

                a.Property(p => p.Street)
                    .IsRequired()
                    .HasMaxLength(30);

                a.Property(p => p.City)
                    .IsRequired()
                    .HasMaxLength(30);
            });
        }
    }
}
