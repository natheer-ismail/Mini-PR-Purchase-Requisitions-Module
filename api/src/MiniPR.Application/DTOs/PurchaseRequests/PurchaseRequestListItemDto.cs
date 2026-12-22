namespace MiniPR.Application.DTOs.PurchaseRequests;

public sealed class PurchaseRequestListItemDto
{
    public int Id { get; set; }

    public string RequestNo { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public string RequestedBy { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public int LineCount { get; set; }

    public decimal TotalAmount { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
