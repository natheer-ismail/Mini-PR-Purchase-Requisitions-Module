namespace MiniPR.Domain.Entities;

/// <summary>
/// Represents an individual line item belonging to a purchase request.
/// </summary>
public class PurchaseRequestLine
{
    public int Id { get; set; }

    public int RequestId { get; set; }

    public int ItemId { get; set; }


    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }

    public PurchaseRequest PurchaseRequest { get; set; } = null!;

    public Item Item { get; set; } = null!;
}
