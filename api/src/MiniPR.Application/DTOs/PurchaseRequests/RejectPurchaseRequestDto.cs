namespace MiniPR.Application.DTOs.PurchaseRequests;

/// <summary>
/// Input model for rejecting a Submitted purchase request with a mandatory reason.
/// </summary>
public sealed class RejectPurchaseRequestDto
{
    public string Note { get; set; } = string.Empty;
}
