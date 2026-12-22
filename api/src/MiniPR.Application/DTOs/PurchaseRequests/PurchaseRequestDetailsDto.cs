namespace MiniPR.Application.DTOs.PurchaseRequests;

public sealed class PurchaseRequestDetailsDto
{
    public int Id { get; set; }

    public string RequestNo { get; set; } = string.Empty;

    public int DepartmentId { get; set; }

    public string DepartmentName { get; set; } = string.Empty;

    public string RequestedBy { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }

    public string? Note { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public List<PurchaseRequestLineDto> Lines { get; set; } = [];
}
