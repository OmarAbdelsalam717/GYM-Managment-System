using GYM.DAL.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GYM.DAL.Data.Configurations
{
    public class MemberConfiguration : IEntityTypeConfiguration<Member>
    {
        public void Configure(EntityTypeBuilder<Member> builder)
        {
            builder.ToTable("Members");

            builder.Property(m => m.Photo)
                .HasMaxLength(255)
                .IsRequired(false);

            builder.Property(m => m.JoinDate)
                .HasDefaultValueSql("GETDATE()")
                .IsRequired();

            builder.OwnsOne(m => m.HealthRecord, hr =>
            {
                hr.Property(h => h.Height)
                    .HasColumnType("decimal(5,2)")
                    .IsRequired();

                hr.Property(h => h.Weight)
                    .HasColumnType("decimal(5,2)")
                    .IsRequired();

                hr.Property(h => h.BloodType)
                    .HasMaxLength(5)
                    .IsRequired();

                hr.Property(h => h.Note)
                    .HasMaxLength(500)
                    .IsRequired(false);
            });
        }
    }
}
