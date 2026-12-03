using GYM.DAL.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GYM.DAL.Data.Configurations
{
    public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
    {
        public void Configure(EntityTypeBuilder<AuditLog> builder)
        {
            builder.ToTable("AuditLogs");

            builder.HasKey(a => a.Id);

            builder.Property(a => a.Action)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(a => a.TableName)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(a => a.UserId)
                .HasMaxLength(150);

            builder.Property(a => a.UserName)
                .HasMaxLength(150);

            builder.Property(a => a.PrimaryKey)
                .HasMaxLength(250);

            builder.HasIndex(a => a.DateTime);
            builder.HasIndex(a => a.TableName);
            builder.HasIndex(a => a.Action);
            builder.HasIndex(a => a.UserName);
        }
    }
}
