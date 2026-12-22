namespace MiniPR.Application.DTOs.PurchaseRequests;

/// <summary>
/// Input model for a single purchase request line.
/// Line totals are always computed server-side and are intentionally excluded.
/// </summary>
public sealed class PurchaseRequestLineInputDto
{
    public int ItemId { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }
}
