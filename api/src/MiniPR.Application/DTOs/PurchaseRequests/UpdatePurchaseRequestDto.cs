namespace MiniPR.Application.DTOs.PurchaseRequests;

/// <summary>
/// Input model for updating an existing Draft purchase request and replacing its lines.
/// </summary>
public sealed class UpdatePurchaseRequestDto
{
    public int DepartmentId { get; set; }

    public string RequestedBy { get; set; } = string.Empty;

    public string? Note { get; set; }

    public List<PurchaseRequestLineInputDto> Lines { get; set; } = [];
}
