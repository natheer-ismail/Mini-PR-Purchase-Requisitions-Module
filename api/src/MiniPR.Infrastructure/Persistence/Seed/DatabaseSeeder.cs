using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MiniPR.Domain.Entities;
using MiniPR.Domain.Enums;

namespace MiniPR.Infrastructure.Persistence.Seed;

/// <summary>
/// يزرع البيانات الأولية (الأقسام والأصناف وطلبين نموذجيين) بشكل Idempotent دون تكرار عند إعادة التشغيل.
/// </summary>
public class DatabaseSeeder
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ILogger<DatabaseSeeder> _logger;

    public DatabaseSeeder(ApplicationDbContext dbContext, ILogger<DatabaseSeeder> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedDepartmentsAsync(cancellationToken);
        await SeedItemsAsync(cancellationToken);
        await SeedSamplePurchaseRequestsAsync(cancellationToken);
    }

    private async Task SeedDepartmentsAsync(CancellationToken cancellationToken)
    {
        var departmentsToSeed = new[]
        {
            new Department { Code = "IT", Name = "Information Technology" },
            new Department { Code = "OPS", Name = "Operations" },
            new Department { Code = "MNT", Name = "Maintenance" },
            new Department { Code = "HR", Name = "Human Resources" }
        };

        var existingCodes = (await _dbContext.Departments
            .Select(d => d.Code)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        var missing = departmentsToSeed
            .Where(d => !existingCodes.Contains(d.Code))
            .ToList();

        if (missing.Count == 0)
        {
            return;
        }

        _dbContext.Departments.AddRange(missing);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} departments.", missing.Count);
    }

    private async Task SeedItemsAsync(CancellationToken cancellationToken)
    {
        var itemsToSeed = new[]
        {
            new Item { Code = "ITM-001", Name = "Business Laptop 14-inch", Unit = "Unit", EstimatedPrice = 1250.00m },
            new Item { Code = "ITM-002", Name = "27-inch IPS Monitor", Unit = "Unit", EstimatedPrice = 340.00m },
            new Item { Code = "ITM-003", Name = "Wireless Ergonomic Keyboard & Mouse Set", Unit = "Set", EstimatedPrice = 85.00m },
            new Item { Code = "ITM-004", Name = "Safety Helmet (ANSI Class E)", Unit = "Piece", EstimatedPrice = 42.50m },
            new Item { Code = "ITM-005", Name = "Industrial Hydraulic Oil (20L)", Unit = "Drum", EstimatedPrice = 165.00m },
            new Item { Code = "ITM-006", Name = "Heavy-Duty Torque Wrench", Unit = "Unit", EstimatedPrice = 210.00m },
            new Item { Code = "ITM-007", Name = "A4 Copy Paper (500 Sheets)", Unit = "Box", EstimatedPrice = 32.00m },
            new Item { Code = "ITM-008", Name = "Ergonomic Office Chair", Unit = "Unit", EstimatedPrice = 295.00m }
        };

        var existingCodes = (await _dbContext.Items
            .Select(i => i.Code)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        var missing = itemsToSeed
            .Where(i => !existingCodes.Contains(i.Code))
            .ToList();

        if (missing.Count == 0)
        {
            return;
        }

        _dbContext.Items.AddRange(missing);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} catalog items.", missing.Count);
    }

    private async Task SeedSamplePurchaseRequestsAsync(CancellationToken cancellationToken)
    {
        var seedRequestNumbers = new[] { "PR-2026-0001", "PR-2026-0002" };

        var existingRequestNumbers = (await _dbContext.PurchaseRequests
            .Where(pr => seedRequestNumbers.Contains(pr.RequestNo))
            .Select(pr => pr.RequestNo)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        if (existingRequestNumbers.Count == seedRequestNumbers.Length)
        {
            return;
        }

        var departmentsByCode = await _dbContext.Departments
            .Where(d => d.Code == "IT" || d.Code == "MNT")
            .ToDictionaryAsync(d => d.Code, cancellationToken);

        var itemsByCode = await _dbContext.Items
            .Where(i => i.Code == "ITM-001" || i.Code == "ITM-002" || i.Code == "ITM-005" || i.Code == "ITM-006")
            .ToDictionaryAsync(i => i.Code, cancellationToken);

        var requestsToAdd = new List<PurchaseRequest>();

        if (!existingRequestNumbers.Contains("PR-2026-0001")
            && departmentsByCode.TryGetValue("IT", out var itDept)
            && itemsByCode.TryGetValue("ITM-001", out var laptop)
            && itemsByCode.TryGetValue("ITM-002", out var monitor))
        {
            var line1Total = 2.00m * laptop.EstimatedPrice;
            var line2Total = 2.00m * monitor.EstimatedPrice;

            requestsToAdd.Add(new PurchaseRequest
            {
                RequestNo = "PR-2026-0001",
                DepartmentId = itDept.Id,
                RequestedBy = "Sara Al-Mansoor",
                Status = PurchaseRequestStatus.Draft,
                TotalAmount = line1Total + line2Total,
                Note = "New hire workstation equipment for Q1 onboarding.",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-2),
                Lines =
                [
                    new PurchaseRequestLine
                    {
                        ItemId = laptop.Id,
                        Quantity = 2.00m,
                        UnitPrice = laptop.EstimatedPrice,
                        LineTotal = line1Total
                    },
                    new PurchaseRequestLine
                    {
                        ItemId = monitor.Id,
                        Quantity = 2.00m,
                        UnitPrice = monitor.EstimatedPrice,
                        LineTotal = line2Total
                    }
                ]
            });
        }

        if (!existingRequestNumbers.Contains("PR-2026-0002")
            && departmentsByCode.TryGetValue("MNT", out var mntDept)
            && itemsByCode.TryGetValue("ITM-005", out var hydraulicOil)
            && itemsByCode.TryGetValue("ITM-006", out var torqueWrench))
        {
            var line1Total = 4.00m * hydraulicOil.EstimatedPrice;
            var line2Total = 1.00m * torqueWrench.EstimatedPrice;

            requestsToAdd.Add(new PurchaseRequest
            {
                RequestNo = "PR-2026-0002",
                DepartmentId = mntDept.Id,
                RequestedBy = "Omar Haddad",
                Status = PurchaseRequestStatus.Submitted,
                TotalAmount = line1Total + line2Total,
                Note = "Preventive maintenance supplies for Plant A.",
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-1),
                Lines =
                [
                    new PurchaseRequestLine
                    {
                        ItemId = hydraulicOil.Id,
                        Quantity = 4.00m,
                        UnitPrice = hydraulicOil.EstimatedPrice,
                        LineTotal = line1Total
                    },
                    new PurchaseRequestLine
                    {
                        ItemId = torqueWrench.Id,
                        Quantity = 1.00m,
                        UnitPrice = torqueWrench.EstimatedPrice,
                        LineTotal = line2Total
                    }
                ]
            });
        }

        if (requestsToAdd.Count == 0)
        {
            return;
        }

        _dbContext.PurchaseRequests.AddRange(requestsToAdd);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded {Count} sample purchase requests.", requestsToAdd.Count);
    }
}
