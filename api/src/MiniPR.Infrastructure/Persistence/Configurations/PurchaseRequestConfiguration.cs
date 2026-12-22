using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniPR.Domain.Entities;
using MiniPR.Domain.Enums;

namespace MiniPR.Infrastructure.Persistence.Configurations;

public class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequest>
{
    public void Configure(EntityTypeBuilder<PurchaseRequest> builder)
    {
        builder.ToTable("purchase_requests", table =>
        {
            table.HasCheckConstraint(
                "ck_purchase_requests_status",
                "status IN ('Draft', 'Submitted', 'Approved', 'Rejected')");
        });

        builder.HasKey(pr => pr.Id);

        builder.Property(pr => pr.Id)
            .HasColumnName("id")
            .UseSerialColumn();

        builder.Property(pr => pr.RequestNo)
            .HasColumnName("request_no")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(pr => pr.DepartmentId)
            .HasColumnName("department_id")
            .IsRequired();

        builder.Property(pr => pr.RequestedBy)
            .HasColumnName("requested_by")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(pr => pr.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(20)
            .HasDefaultValueSql("'Draft'")
            .HasSentinel((PurchaseRequestStatus)(-1))
            .IsRequired();

        builder.Property(pr => pr.TotalAmount)
            .HasColumnName("total_amount")
            .HasPrecision(18, 2)
            .HasDefaultValueSql("0.00")
            .IsRequired();

        builder.Property(pr => pr.Note)
            .HasColumnName("note")
            .HasColumnType("text")
            .IsRequired(false);

        builder.Property(pr => pr.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("NOW()")
            .IsRequired();

        builder.HasIndex(pr => pr.RequestNo)
            .IsUnique();

        builder.HasIndex(pr => new { pr.Status, pr.CreatedAt })
            .HasDatabaseName("idx_pr_status_created")
            .IsDescending(false, true);

        builder.HasOne(pr => pr.Department)
            .WithMany(d => d.PurchaseRequests)
            .HasForeignKey(pr => pr.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
