using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MiniPR.Application;
using MiniPR.Application.DTOs.PurchaseRequests;
using MiniPR.Application.Exceptions;
using MiniPR.Application.Interfaces.Services;
using MiniPR.Application.Services;
using MiniPR.Application.Validators;
using MiniPR.Domain.Enums;
using MiniPR.Infrastructure;
using MiniPR.Tests.Helpers;

namespace MiniPR.Tests;

public class PurchaseRequestServiceTests
{
    private static PurchaseRequestService CreateService(
        SqliteTestHarness harness,
        IRequestNumberGenerator? generator = null)
    {
        return new PurchaseRequestService(
            harness.DbContext,
            generator ?? new InMemorySequenceRequestNumberGenerator(),
            new CreatePurchaseRequestValidator(harness.DbContext),
            new UpdatePurchaseRequestValidator(harness.DbContext),
            new RejectPurchaseRequestValidator());
    }

    [Fact]
    public void DependencyInjection_RegistersApplicationAndInfrastructureServices()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Host=localhost;Port=5432;Database=minipr_test;Username=u;Password=p"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(configuration);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPurchaseRequestService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ILookupService>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IRequestNumberGenerator>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<FluentValidation.IValidator<CreatePurchaseRequestDto>>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<FluentValidation.IValidator<UpdatePurchaseRequestDto>>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<FluentValidation.IValidator<RejectPurchaseRequestDto>>());
    }

    [Fact]
    public async Task CreateAsync_CalculatesLineTotalsAndTotalAmountServerSide()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        var created = await service.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = "  Sara Al-Mansoor  ",
            Note = "  Quarterly procurement  ",
            Lines =
            [
                new PurchaseRequestLineInputDto { ItemId = harness.LaptopItem.Id, Quantity = 2m, UnitPrice = 15.50m },
                new PurchaseRequestLineInputDto { ItemId = harness.MonitorItem.Id, Quantity = 3m, UnitPrice = 10.00m }
            ]
        });

        Assert.Equal("Draft", created.Status);
        Assert.Equal("Sara Al-Mansoor", created.RequestedBy);
        Assert.Equal("Quarterly procurement", created.Note);
        Assert.Equal(61.00m, created.TotalAmount);
        Assert.Equal(2, created.Lines.Count);
        Assert.Equal(31.00m, created.Lines[0].LineTotal);
        Assert.Equal(30.00m, created.Lines[1].LineTotal);
    }

    [Fact]
    public async Task CreateAsync_UsesMidpointRoundingAwayFromZero()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        var created = await service.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = "Rounding Check",
            Lines =
            [
                // 0.005 * 1 = 0.005 -> rounds away from zero to 0.01 (banker's rounding would give 0.00)
                new PurchaseRequestLineInputDto { ItemId = harness.PaperItem.Id, Quantity = 1m, UnitPrice = 0.005m },
                // 0.025 * 1 = 0.025 -> rounds away from zero to 0.03 (banker's rounding would give 0.02)
                new PurchaseRequestLineInputDto { ItemId = harness.PaperItem.Id, Quantity = 1m, UnitPrice = 0.025m }
            ]
        });

        Assert.Equal(0.01m, created.Lines[0].LineTotal);
        Assert.Equal(0.03m, created.Lines[1].LineTotal);
        Assert.Equal(0.04m, created.TotalAmount);
    }

    [Fact]
    public async Task CreateAsync_IgnoresForgedTotalsFromClientPayload()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        var forgedJson = $$"""
        {
          "departmentId": {{harness.ItDepartment.Id}},
          "requestedBy": "Client With Forged Totals",
          "totalAmount": 1.00,
          "lines": [
            { "itemId": {{harness.LaptopItem.Id}}, "quantity": 2, "unitPrice": 10.00, "lineTotal": 1.00 }
          ]
        }
        """;

        var dto = JsonSerializer.Deserialize<CreatePurchaseRequestDto>(
            forgedJson,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

        var created = await service.CreateAsync(dto);

        Assert.Equal(20.00m, created.TotalAmount);
        Assert.Single(created.Lines);
        Assert.Equal(20.00m, created.Lines[0].LineTotal);
    }

    [Fact]
    public async Task CreateAsync_RejectsEmptyLines()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = "User",
            Lines = []
        }));
    }

    [Fact]
    public async Task CreateAsync_RejectsNonExistentDepartmentOrItem()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        var ex = await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = 99999,
            RequestedBy = "User",
            Lines =
            [
                new PurchaseRequestLineInputDto { ItemId = 88888, Quantity = 1m, UnitPrice = 10m }
            ]
        }));

        Assert.Contains("DepartmentId", ex.Errors.Keys);
        Assert.Contains("Lines[0].ItemId", ex.Errors.Keys);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-2, 10)]
    [InlineData(2, 0)]
    [InlineData(2, -5)]
    public async Task CreateAsync_RejectsNonPositiveQuantityOrUnitPrice(decimal qty, decimal price)
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = "User",
            Lines =
            [
                new PurchaseRequestLineInputDto { ItemId = harness.LaptopItem.Id, Quantity = qty, UnitPrice = price }
            ]
        }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateAsync_RejectsBlankRequestedBy(string requestedBy)
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = requestedBy,
            Lines =
            [
                new PurchaseRequestLineInputDto { ItemId = harness.LaptopItem.Id, Quantity = 1m, UnitPrice = 10m }
            ]
        }));
    }

    [Fact]
    public async Task CreateAsync_AllowsDuplicateItemIdsAndPreservesLineOrder()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        var created = await service.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = "Duplicate Item Requester",
            Lines =
            [
                new PurchaseRequestLineInputDto { ItemId = harness.LaptopItem.Id, Quantity = 1m, UnitPrice = 100m },
                new PurchaseRequestLineInputDto { ItemId = harness.MonitorItem.Id, Quantity = 2m, UnitPrice = 50m },
                new PurchaseRequestLineInputDto { ItemId = harness.LaptopItem.Id, Quantity = 3m, UnitPrice = 120m }
            ]
        });

        Assert.Equal(3, created.Lines.Count);
        Assert.Equal(harness.LaptopItem.Id, created.Lines[0].ItemId);
        Assert.Equal(100.00m, created.Lines[0].LineTotal);
        Assert.Equal(harness.MonitorItem.Id, created.Lines[1].ItemId);
        Assert.Equal(100.00m, created.Lines[1].LineTotal);
        Assert.Equal(harness.LaptopItem.Id, created.Lines[2].ItemId);
        Assert.Equal(360.00m, created.Lines[2].LineTotal);
        Assert.Equal(560.00m, created.TotalAmount);
    }

    [Fact]
    public async Task Workflow_AllowsDraftToSubmittedToApproved_AndBlocksInvalidTransitions()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        var draft = await service.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = "Workflow Tester",
            Lines = [new PurchaseRequestLineInputDto { ItemId = harness.LaptopItem.Id, Quantity = 1m, UnitPrice = 500m }]
        });

        // Draft cannot be approved or rejected directly
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ApproveAsync(draft.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.RejectAsync(draft.Id, new RejectPurchaseRequestDto { Note = "Not submitted yet" }));

        // Draft -> Submitted
        var submitted = await service.SubmitAsync(draft.Id);
        Assert.Equal("Submitted", submitted.Status);

        // Submitted cannot be submitted again, updated, or deleted
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.SubmitAsync(draft.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(draft.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(draft.Id, new UpdatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = "Modified",
            Lines = [new PurchaseRequestLineInputDto { ItemId = harness.LaptopItem.Id, Quantity = 2m, UnitPrice = 500m }]
        }));

        // Submitted -> Approved
        var approved = await service.ApproveAsync(draft.Id);
        Assert.Equal("Approved", approved.Status);

        // Approved is terminal
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.SubmitAsync(draft.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ApproveAsync(draft.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.RejectAsync(draft.Id, new RejectPurchaseRequestDto { Note = "Too late" }));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(draft.Id));
    }

    [Fact]
    public async Task RejectAsync_RequiresReason_PreservesExistingNote_AndIsTerminal()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        var draft = await service.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.OpsDepartment.Id,
            RequestedBy = "Requester",
            Note = "Urgent request for Q2.",
            Lines = [new PurchaseRequestLineInputDto { ItemId = harness.PaperItem.Id, Quantity = 5m, UnitPrice = 32m }]
        });

        await service.SubmitAsync(draft.Id);

        // Blank reason fails validation
        await Assert.ThrowsAsync<ValidationException>(() =>
            service.RejectAsync(draft.Id, new RejectPurchaseRequestDto { Note = "   " }));

        var rejected = await service.RejectAsync(draft.Id, new RejectPurchaseRequestDto
        {
            Note = "Exceeds quarterly budget."
        });

        Assert.Equal("Rejected", rejected.Status);
        Assert.Equal("Urgent request for Q2.\n\nRejection reason: Exceeds quarterly budget.", rejected.Note);

        // Rejected is terminal
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ApproveAsync(draft.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.SubmitAsync(draft.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.RejectAsync(draft.Id, new RejectPurchaseRequestDto { Note = "Again" }));
    }

    [Fact]
    public async Task UpdateAndDelete_WorkOnDraft_AndAtomicallyReplaceLines()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var service = CreateService(harness);

        var draft = await service.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = "Initial User",
            Lines = [new PurchaseRequestLineInputDto { ItemId = harness.LaptopItem.Id, Quantity = 1m, UnitPrice = 100m }]
        });

        var updated = await service.UpdateAsync(draft.Id, new UpdatePurchaseRequestDto
        {
            DepartmentId = harness.OpsDepartment.Id,
            RequestedBy = "Updated User",
            Note = "Updated note",
            Lines =
            [
                new PurchaseRequestLineInputDto { ItemId = harness.MonitorItem.Id, Quantity = 2m, UnitPrice = 250m },
                new PurchaseRequestLineInputDto { ItemId = harness.PaperItem.Id, Quantity = 4m, UnitPrice = 25m }
            ]
        });

        Assert.Equal(harness.OpsDepartment.Id, updated.DepartmentId);
        Assert.Equal("Updated User", updated.RequestedBy);
        Assert.Equal(600.00m, updated.TotalAmount);
        Assert.Equal(2, updated.Lines.Count);

        await service.DeleteAsync(draft.Id);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(draft.Id));
        Assert.Equal(0, await harness.DbContext.PurchaseRequestLines.CountAsync());
    }

    [Fact]
    public async Task RequestNumberGenerator_ProducesUniqueFormattedNumbers()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var generator = new InMemorySequenceRequestNumberGenerator(startAt: 2);
        var service = CreateService(harness, generator);

        var numbers = new HashSet<string>();
        var expectedPrefix = $"PR-{DateTime.UtcNow.Year}-";

        for (var i = 0; i < 5; i++)
        {
            var pr = await service.CreateAsync(new CreatePurchaseRequestDto
            {
                DepartmentId = harness.ItDepartment.Id,
                RequestedBy = $"User {i}",
                Lines = [new PurchaseRequestLineInputDto { ItemId = harness.PaperItem.Id, Quantity = 1m, UnitPrice = 10m }]
            });

            Assert.StartsWith(expectedPrefix, pr.RequestNo);
            Assert.True(numbers.Add(pr.RequestNo), $"Duplicate RequestNo generated: {pr.RequestNo}");
        }

        Assert.Equal(5, numbers.Count);
    }

    [Fact]
    public async Task CreateAndUpdate_AreAtomicOnFailure_NoPartialDataPersisted()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var failingService = CreateService(harness, new FailingRequestNumberGenerator());

        await Assert.ThrowsAsync<InvalidOperationException>(() => failingService.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = "Will Rollback",
            Lines = [new PurchaseRequestLineInputDto { ItemId = harness.LaptopItem.Id, Quantity = 1m, UnitPrice = 100m }]
        }));

        Assert.Equal(0, await harness.DbContext.PurchaseRequests.CountAsync());
        Assert.Equal(0, await harness.DbContext.PurchaseRequestLines.CountAsync());

        // Create valid Draft, then fail an Update with invalid ItemId -> original Draft must remain untouched
        var validService = CreateService(harness);
        var draft = await validService.CreateAsync(new CreatePurchaseRequestDto
        {
            DepartmentId = harness.ItDepartment.Id,
            RequestedBy = "Original",
            Lines = [new PurchaseRequestLineInputDto { ItemId = harness.LaptopItem.Id, Quantity = 2m, UnitPrice = 100m }]
        });

        await Assert.ThrowsAsync<ValidationException>(() => validService.UpdateAsync(draft.Id, new UpdatePurchaseRequestDto
        {
            DepartmentId = harness.OpsDepartment.Id,
            RequestedBy = "Should Not Persist",
            Lines = [new PurchaseRequestLineInputDto { ItemId = 99999, Quantity = 5m, UnitPrice = 50m }]
        }));

        var reloaded = await validService.GetByIdAsync(draft.Id);
        Assert.Equal("Original", reloaded.RequestedBy);
        Assert.Equal(200.00m, reloaded.TotalAmount);
        Assert.Single(reloaded.Lines);
    }

    [Fact]
    public async Task LookupService_ReturnsDepartmentsAndCaseInsensitiveItemSearch()
    {
        await using var harness = await SqliteTestHarness.CreateAsync();
        var lookup = new LookupService(harness.DbContext);

        var departments = await lookup.GetDepartmentsAsync();
        Assert.Equal(2, departments.Count);

        var allItems = await lookup.GetItemsAsync();
        Assert.Equal(3, allItems.Count);

        var searched = await lookup.GetItemsAsync("laptop");
        Assert.Single(searched);
        Assert.Equal("ITM-001", searched[0].Code);
    }
}
