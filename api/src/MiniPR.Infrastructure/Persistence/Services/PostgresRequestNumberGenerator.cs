using Microsoft.EntityFrameworkCore;
using MiniPR.Application.Interfaces.Services;

namespace MiniPR.Infrastructure.Persistence.Services;

/// <summary>
/// يولّد أرقام طلبات شراء فريدة وآمنة للتزامن (PR-YYYY-NNNN) اعتماداً على Sequence في PostgreSQL.
/// ملاحظة: قد تظهر فجوات رقمية عند تراجع إحدى المعاملات وهو سلوك طبيعي للـ Sequences في PostgreSQL.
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
