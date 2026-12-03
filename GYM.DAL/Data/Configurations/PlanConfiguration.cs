using GYM.DAL.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GYM.DAL.Data.Configurations
{
    public class PlanConfiguration : IEntityTypeConfiguration<Plan>
    {
        public void Configure(EntityTypeBuilder<Plan> builder)
        {
            builder.ToTable("Plans", t =>
            {
                t.HasCheckConstraint("CK_Plan_DurationDays", "[DurationDays] >= 1 AND [DurationDays] <= 365");
            });

            builder.HasKey(p => p.Id);

            builder.Property(p => p.Name)
                .IsRequired()
                .HasMaxLength(50);

            builder.Property(p => p.Description)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(p => p.Price)
                .HasColumnType("decimal(10,2)")
                .IsRequired();

            builder.Property(p => p.DurationDays)
                .IsRequired();

            builder.Property(p => p.IsActive)
                .IsRequired();

            builder.Property(p => p.CreatedAt)
                .HasDefaultValueSql("GETDATE()")
                .IsRequired();

            // Seed default plans
            builder.HasData(
                new Plan
                {
                    Id = 1,
                    Name = "Basic Plan",
                    Description = "Access to gym floor and standard cardio equipment.",
                    DurationDays = 30,
                    Price = 500.00m,
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new Plan
                {
                    Id = 2,
                    Name = "Standard Plan",
                    Description = "Includes gym equipment and 2 group classes per week.",
                    DurationDays = 90,
                    Price = 1200.00m,
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new Plan
                {
                    Id = 3,
                    Name = "Premium Plan",
                    Description = "Unlimited classes, personal locker, sauna, and pool access.",
                    DurationDays = 180,
                    Price = 2200.00m,
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new Plan
                {
                    Id = 4,
                    Name = "Annual VIP Plan",
                    Description = "Full access, personal training sessions, nutrition planning, and VIP lounge.",
                    DurationDays = 365,
                    Price = 4000.00m,
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                }
            );
        }
    }
}
