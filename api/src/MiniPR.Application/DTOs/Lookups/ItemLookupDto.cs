namespace MiniPR.Application.DTOs.Lookups;

public sealed class ItemLookupDto
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Unit { get; set; } = string.Empty;

    public decimal EstimatedPrice { get; set; }
}
