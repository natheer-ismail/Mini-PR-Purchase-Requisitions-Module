using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using MiniPR.Domain.Entities;
using MiniPR.Domain.Enums;

namespace MiniPR.Application.Interfaces.Persistence;

/// <summary>
/// Persistence boundary exposed to the Application layer without coupling to Infrastructure or Npgsql.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Department> Departments { get; }

    DbSet<Item> Items { get; }

    DbSet<PurchaseRequest> PurchaseRequests { get; }

    DbSet<PurchaseRequestLine> PurchaseRequestLines { get; }

    DatabaseFacade Database { get; }

    /// <summary>
    /// Queries catalog items using provider-optimized case-insensitive matching (PostgreSQL ILIKE).
    /// </summary>
    IQueryable<Item> SearchItems(string? search);

    /// <summary>
    /// Queries purchase requests by request number or requester name using provider-optimized case-insensitive matching (PostgreSQL ILIKE).
    /// </summary>
    IQueryable<PurchaseRequest> SearchPurchaseRequests(string? search);

    /// <summary>
    /// Atomically transitions a purchase request status only if its current status matches <paramref name="expectedStatus"/>.
    /// Returns true if the row was updated; false if the row does not exist or its status no longer matches.
    /// </summary>
    Task<bool> TryTransitionStatusAsync(
        int purchaseRequestId,
        PurchaseRequestStatus expectedStatus,
        PurchaseRequestStatus newStatus,
        string? updatedNote = null,
        bool updateNote = false,
        CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
