using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MiniPR.Application.Interfaces.Services;
using MiniPR.Domain.Entities;
using MiniPR.Infrastructure.Persistence;

namespace MiniPR.Tests.Helpers;

/// <summary>
/// Test-only DbContext subclass that adapts PostgreSQL's NOW() default to SQLite's CURRENT_TIMESTAMP
/// so relational transactions, foreign keys, cascades, and ExecuteUpdateAsync can be verified in-memory.
/// </summary>
internal sealed class SqliteTestDbContext : ApplicationDbContext
{
    public SqliteTestDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // SQLite does not support PostgreSQL sequences or NOW() default SQL.
        modelBuilder.Model.RemoveAnnotation(Microsoft.EntityFrameworkCore.Metadata.RelationalAnnotationNames.Sequences);

        modelBuilder.Entity<PurchaseRequest>()
            .Property(pr => pr.CreatedAt)
            .HasConversion(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.DateTimeOffsetToStringConverter())
            .HasDefaultValueSql("CURRENT_TIMESTAMP");
    }
}

/// <summary>
/// Thread-safe in-memory sequence generator mimicking PostgreSQL's pr_request_no_seq for service tests.
/// </summary>
internal sealed class InMemorySequenceRequestNumberGenerator : IRequestNumberGenerator
{
    private long _counter;

    public InMemorySequenceRequestNumberGenerator(long startAt = 2)
    {
        _counter = startAt;
    }

    public Task<string> GenerateAsync(CancellationToken cancellationToken = default)
    {
        var next = Interlocked.Increment(ref _counter);
        return Task.FromResult($"PR-{DateTime.UtcNow.Year}-{next:D4}");
    }
}

internal sealed class FailingRequestNumberGenerator : IRequestNumberGenerator
{
    public Task<string> GenerateAsync(CancellationToken cancellationToken = default)
    {
        throw new InvalidOperationException("Simulated sequence failure.");
    }
}

internal sealed class SqliteTestHarness : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public SqliteTestDbContext DbContext { get; }

    public Department ItDepartment { get; }

    public Department OpsDepartment { get; }

    public Item LaptopItem { get; }

    public Item MonitorItem { get; }

    public Item PaperItem { get; }

    private SqliteTestHarness(
        SqliteConnection connection,
        SqliteTestDbContext dbContext,
        Department itDept,
        Department opsDept,
        Item laptop,
        Item monitor,
        Item paper)
    {
        _connection = connection;
        DbContext = dbContext;
        ItDepartment = itDept;
        OpsDepartment = opsDept;
        LaptopItem = laptop;
        MonitorItem = monitor;
        PaperItem = paper;
    }

    public static async Task<SqliteTestHarness> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;

        var dbContext = new SqliteTestDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var itDept = new Department { Code = "IT", Name = "Information Technology" };
        var opsDept = new Department { Code = "OPS", Name = "Operations" };
        var laptop = new Item { Code = "ITM-001", Name = "Business Laptop 14-inch", Unit = "Unit", EstimatedPrice = 1250.00m };
        var monitor = new Item { Code = "ITM-002", Name = "27-inch IPS Monitor", Unit = "Unit", EstimatedPrice = 340.00m };
        var paper = new Item { Code = "ITM-007", Name = "A4 Copy Paper", Unit = "Box", EstimatedPrice = 32.00m };

        dbContext.Departments.AddRange(itDept, opsDept);
        dbContext.Items.AddRange(laptop, monitor, paper);
        await dbContext.SaveChangesAsync();

        return new SqliteTestHarness(connection, dbContext, itDept, opsDept, laptop, monitor, paper);
    }

    public async ValueTask DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
