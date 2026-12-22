namespace MiniPR.Application.DTOs.Common;

/// <summary>
/// Standardized paginated response envelope.
/// </summary>
public sealed class PagedResponse<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];

    public int Page { get; init; }

    public int Size { get; init; }

    public int TotalCount { get; init; }

    public int TotalPages => Size > 0 ? (int)Math.Ceiling(TotalCount / (double)Size) : 0;
}
