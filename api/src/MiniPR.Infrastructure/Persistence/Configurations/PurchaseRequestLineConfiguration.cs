using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniPR.Domain.Entities;

namespace MiniPR.Infrastructure.Persistence.Configurations;

public class PurchaseRequestLineConfiguration : IEntityTypeConfiguration<PurchaseRequestLine>
{
    public void Configure(EntityTypeBuilder<PurchaseRequestLine> builder)
    {
        builder.ToTable("purchase_request_lines", table =>
        {
            table.HasCheckConstraint("ck_purchase_request_lines_quantity_positive", "quantity > 0");
            table.HasCheckConstraint("ck_purchase_request_lines_unit_price_positive", "unit_price > 0");
        });

        builder.HasKey(line => line.Id);

        builder.Property(line => line.Id)
            .HasColumnName("id")
            .UseSerialColumn();

        builder.Property(line => line.RequestId)
            .HasColumnName("request_id")
            .IsRequired();

        builder.Property(line => line.ItemId)
            .HasColumnName("item_id")
            .IsRequired();

        builder.Property(line => line.Quantity)
            .HasColumnName("quantity")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(line => line.UnitPrice)
            .HasColumnName("unit_price")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(line => line.LineTotal)
            .HasColumnName("line_total")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.HasOne(line => line.PurchaseRequest)
            .WithMany(pr => pr.Lines)
            .HasForeignKey(line => line.RequestId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(line => line.Item)
            .WithMany(i => i.PurchaseRequestLines)
            .HasForeignKey(line => line.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
