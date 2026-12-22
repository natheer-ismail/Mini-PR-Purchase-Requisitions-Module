namespace MiniPR.Domain.Entities;

/// <summary>
/// Represents a catalog item that can be requested on a purchase request line.
/// </summary>
public class Item
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    public decimal EstimatedPrice { get; set; }

    public ICollection<PurchaseRequestLine> PurchaseRequestLines { get; set; } = new List<PurchaseRequestLine>();
}
