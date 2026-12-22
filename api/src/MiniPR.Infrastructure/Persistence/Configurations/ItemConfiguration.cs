using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniPR.Domain.Entities;

namespace MiniPR.Infrastructure.Persistence.Configurations;

public class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("items", table =>
        {
            table.HasCheckConstraint("ck_items_estimated_price_positive", "estimated_price > 0");
        });

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id)
            .HasColumnName("id")
            .UseSerialColumn();

        builder.Property(i => i.Code)
            .HasColumnName("code")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(i => i.Name)
            .HasColumnName("name")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(i => i.Unit)
            .HasColumnName("unit")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(i => i.EstimatedPrice)
            .HasColumnName("estimated_price")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.HasIndex(i => i.Code)
            .IsUnique();
    }
}
