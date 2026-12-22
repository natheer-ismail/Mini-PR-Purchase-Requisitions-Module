using MiniPR.Domain.Enums;

namespace MiniPR.Domain.Entities;

/// <summary>
/// Represents a purchase requisition header submitted by a department.
/// </summary>
public class PurchaseRequest
{
    public int Id { get; set; }

    public string RequestNo { get; set; } = string.Empty;

    public int DepartmentId { get; set; }

    public string RequestedBy { get; set; } = string.Empty;

    public PurchaseRequestStatus Status { get; set; } = PurchaseRequestStatus.Draft;

    public decimal TotalAmount { get; set; }

    public string? Note { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Department Department { get; set; } = null!;

    public ICollection<PurchaseRequestLine> Lines { get; set; } = new List<PurchaseRequestLine>();
}
