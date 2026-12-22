namespace MiniPR.Application.DTOs.PurchaseRequests;

public sealed class PurchaseRequestLineDto
{
    public int Id { get; set; }

    public int ItemId { get; set; }

    public string ItemCode { get; set; } = string.Empty;

    public string ItemName { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}
