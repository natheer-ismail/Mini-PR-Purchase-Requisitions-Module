namespace MiniPR.Domain.Enums;

/// <summary>
/// Represents the lifecycle state of a purchase request.
/// </summary>
public enum PurchaseRequestStatus
{
    Draft,
    Submitted,
    Approved,
    Rejected
}
