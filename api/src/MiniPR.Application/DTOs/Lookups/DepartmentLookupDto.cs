namespace MiniPR.Application.DTOs.Lookups;

public sealed class DepartmentLookupDto
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
}
