namespace MiniPR.Application.DTOs.PurchaseRequests;

/// <summary>
/// Input model for creating a new purchase request in Draft status.
/// </summary>
public sealed class CreatePurchaseRequestDto
{
    public int DepartmentId { get; set; }

    public string RequestedBy { get; set; } = string.Empty;

    public string? Note { get; set; }

    public List<PurchaseRequestLineInputDto> Lines { get; set; } = [];
}
