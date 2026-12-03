using GYM.DAL.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GYM.DAL.Data.Configurations
{
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> builder)
        {
            builder.ToTable("Categories");

            builder.HasKey(c => c.Id);

            builder.Property(c => c.CategoryName)
                .IsRequired()
                .HasMaxLength(20);

            builder.Property(c => c.CreatedAt)
                .HasDefaultValueSql("GETDATE()")
                .IsRequired();

            // Seeded Data
            builder.HasData(
                new Category { Id = 1, CategoryName = "Cardio", CreatedAt = new DateTime(2026, 1, 1) },
                new Category { Id = 2, CategoryName = "Yoga", CreatedAt = new DateTime(2026, 1, 1) },
                new Category { Id = 3, CategoryName = "Boxing", CreatedAt = new DateTime(2026, 1, 1) },
                new Category { Id = 4, CategoryName = "CrossFit", CreatedAt = new DateTime(2026, 1, 1) },
                new Category { Id = 5, CategoryName = "Strength", CreatedAt = new DateTime(2026, 1, 1) }
            );
        }
    }
}
