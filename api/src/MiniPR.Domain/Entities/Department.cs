namespace MiniPR.Domain.Entities;

/// <summary>
/// Represents an organizational department that initiates purchase requests.
/// </summary>
public class Department
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public ICollection<PurchaseRequest> PurchaseRequests { get; set; } = new List<PurchaseRequest>();
}
