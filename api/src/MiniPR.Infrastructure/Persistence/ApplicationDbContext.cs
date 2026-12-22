using Microsoft.EntityFrameworkCore;
using MiniPR.Application.Interfaces.Persistence;
using MiniPR.Domain.Entities;
using MiniPR.Domain.Enums;

namespace MiniPR.Infrastructure.Persistence;

/// <summary>
/// EF Core database context for the Mini PR module.
/// </summary>
public class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public const string PurchaseRequestNumberSequenceName = "pr_request_no_seq";

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Item> Items => Set<Item>();

    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();

    public DbSet<PurchaseRequestLine> PurchaseRequestLines => Set<PurchaseRequestLine>();

    public IQueryable<Item> SearchItems(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return Items;
        }

        var pattern = $"%{search.Trim()}%";

        // Execute case-insensitive search directly in PostgreSQL using ILIKE.
        if (Database.IsNpgsql())
        {
            return Items.Where(i =>
                EF.Functions.ILike(i.Code, pattern) ||
                EF.Functions.ILike(i.Name, pattern));
        }

        return Items.Where(i =>
            EF.Functions.Like(i.Code, pattern) ||
            EF.Functions.Like(i.Name, pattern));
    }

    public IQueryable<PurchaseRequest> SearchPurchaseRequests(string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return PurchaseRequests;
        }

        var pattern = $"%{search.Trim()}%";

        if (Database.IsNpgsql())
        {
            return PurchaseRequests.Where(pr =>
                EF.Functions.ILike(pr.RequestNo, pattern) ||
                EF.Functions.ILike(pr.RequestedBy, pattern));
        }

        return PurchaseRequests.Where(pr =>
            EF.Functions.Like(pr.RequestNo, pattern) ||
            EF.Functions.Like(pr.RequestedBy, pattern));
    }

    /// <summary>
    /// تنفيذ تحديث شرطي ذري للحالة (والملاحظة اختيارياً) لمنع تعارضات التزامن، مع فصل الكيان المتتبع محلياً.
    /// </summary>
    public async Task<bool> TryTransitionStatusAsync(
        int purchaseRequestId,
        PurchaseRequestStatus expectedStatus,
        PurchaseRequestStatus newStatus,
        string? updatedNote = null,
        bool updateNote = false,
        CancellationToken cancellationToken = default)
    {
        var query = PurchaseRequests.Where(pr => pr.Id == purchaseRequestId && pr.Status == expectedStatus);

        int affectedRows;
        if (updateNote)
        {
            affectedRows = await query.ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(pr => pr.Status, newStatus)
                    .SetProperty(pr => pr.Note, updatedNote),
                cancellationToken);
        }
        else
        {
            affectedRows = await query.ExecuteUpdateAsync(
                setters => setters.SetProperty(pr => pr.Status, newStatus),
                cancellationToken);
        }

        if (affectedRows == 1)
        {
            // Keep the local change tracker consistent after ExecuteUpdateAsync bypasses tracked entities.
            var trackedEntry = ChangeTracker.Entries<PurchaseRequest>()
                .FirstOrDefault(e => e.Entity.Id == purchaseRequestId);

            if (trackedEntry is not null)
            {
                trackedEntry.State = EntityState.Detached;
            }
        }

        return affectedRows == 1;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Sequence starts at 3 to avoid colliding with the two seeded sample requests (PR-2026-0001, PR-2026-0002).
        modelBuilder.HasSequence<long>(PurchaseRequestNumberSequenceName)
            .StartsAt(3)
            .IncrementsBy(1);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
