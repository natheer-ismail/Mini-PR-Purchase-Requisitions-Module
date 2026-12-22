namespace MiniPR.Application.Interfaces.Services;

/// <summary>
/// Generates unique, concurrency-safe purchase request numbers (PR-YYYY-NNNN).
/// </summary>
public interface IRequestNumberGenerator
{
    Task<string> GenerateAsync(CancellationToken cancellationToken = default);
}
