using Microsoft.EntityFrameworkCore;
using MiniPR.Application.Interfaces.Services;

namespace MiniPR.Infrastructure.Persistence.Services;

/// <summary>
/// Generates concurrency-safe purchase request numbers (PR-YYYY-NNNN) backed by a PostgreSQL sequence.
/// Note: PostgreSQL sequences may leave gaps if a transaction rolls back; this is expected behavior.
/// </summary>
public sealed class PostgresRequestNumberGenerator : IRequestNumberGenerator
{
    private readonly ApplicationDbContext _dbContext;

    public PostgresRequestNumberGenerator(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string> GenerateAsync(CancellationToken cancellationToken = default)
    {
        var nextValue = await _dbContext.Database
            .SqlQueryRaw<long>(
                $"SELECT nextval('{ApplicationDbContext.PurchaseRequestNumberSequenceName}') AS \"Value\"")
            .SingleAsync(cancellationToken);

        return $"PR-{DateTime.UtcNow.Year}-{nextValue:D4}";
    }
}
