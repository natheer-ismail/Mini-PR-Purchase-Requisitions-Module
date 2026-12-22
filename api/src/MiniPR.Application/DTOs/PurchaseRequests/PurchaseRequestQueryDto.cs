using MiniPR.Domain.Enums;

namespace MiniPR.Application.DTOs.PurchaseRequests;

/// <summary>
/// Query parameters for searching, filtering, and paginating purchase requests.
/// </summary>
public sealed class PurchaseRequestQueryDto
{
    public string? Search { get; set; }

    public PurchaseRequestStatus? Status { get; set; }

    public int? DepartmentId { get; set; }

    public int Page { get; set; } = 1;

    public int Size { get; set; } = 10;
}
