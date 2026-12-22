using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MiniPR.Application.DTOs.Common;
using MiniPR.Application.DTOs.Lookups;
using MiniPR.Application.DTOs.PurchaseRequests;
using MiniPR.Application.Interfaces.Persistence;
using MiniPR.Application.Interfaces.Services;
using MiniPR.Domain.Entities;
using MiniPR.Infrastructure.Persistence;
using MiniPR.Tests.Helpers;

namespace MiniPR.Tests;

public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public Department ItDepartment { get; private set; } = null!;
    public Department OpsDepartment { get; private set; } = null!;
    public Item LaptopItem { get; private set; } = null!;
    public Item MonitorItem { get; private set; } = null!;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=minipr_testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<ApplicationDbContext>();
            services.RemoveAll<IApplicationDbContext>();
            services.RemoveAll<IRequestNumberGenerator>();

            services.AddScoped<ApplicationDbContext>(_ =>
            {
                var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseSqlite(_connection)
                    .Options;
                return new SqliteTestDbContext(options);
            });

            services.AddScoped<IApplicationDbContext>(sp =>
                sp.GetRequiredService<ApplicationDbContext>());

            services.AddSingleton<IRequestNumberGenerator>(
                new InMemorySequenceRequestNumberGenerator(startAt: 2));
        });
    }

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.EnsureCreatedAsync();

        ItDepartment = new Department { Code = "IT", Name = "Information Technology" };
        OpsDepartment = new Department { Code = "OPS", Name = "Operations" };
        LaptopItem = new Item { Code = "ITM-001", Name = "Business Laptop 14-inch", Unit = "Unit", EstimatedPrice = 1250.00m };
        MonitorItem = new Item { Code = "ITM-002", Name = "27-inch IPS Monitor", Unit = "Unit", EstimatedPrice = 340.00m };

        db.Departments.AddRange(ItDepartment, OpsDepartment);
        db.Items.AddRange(LaptopItem, MonitorItem);
        await db.SaveChangesAsync();
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

public class ApiEndpointsTests : IClassFixture<ApiWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ApiWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ApiEndpointsTests(ApiWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task LookupsEndpoints_ReturnDepartmentsAndFilteredItems()
    {
        var deptResponse = await _client.GetAsync("/api/lookups/departments");
        Assert.Equal(HttpStatusCode.OK, deptResponse.StatusCode);

        var departments = await deptResponse.Content.ReadFromJsonAsync<List<DepartmentLookupDto>>(JsonOptions);
        Assert.NotNull(departments);
        Assert.True(departments.Count >= 2);

        var allItemsResponse = await _client.GetAsync("/api/lookups/items");
        Assert.Equal(HttpStatusCode.OK, allItemsResponse.StatusCode);
        var allItems = await allItemsResponse.Content.ReadFromJsonAsync<List<ItemLookupDto>>(JsonOptions);
        Assert.NotNull(allItems);
        Assert.True(allItems.Count >= 2);

        var searchResponse = await _client.GetAsync("/api/lookups/items?search=laptop");
        Assert.Equal(HttpStatusCode.OK, searchResponse.StatusCode);
        var filteredItems = await searchResponse.Content.ReadFromJsonAsync<List<ItemLookupDto>>(JsonOptions);
        Assert.NotNull(filteredItems);
        Assert.Single(filteredItems);
        Assert.Equal("ITM-001", filteredItems[0].Code);
    }

    [Fact]
    public async Task PurchaseRequestLifecycle_CrudSubmitApprove_ReturnsExpectedStatusCodes()
    {
        // POST -> 201 Created
        var createPayload = new CreatePurchaseRequestDto
        {
            DepartmentId = _factory.ItDepartment.Id,
            RequestedBy = "HTTP Tester",
            Note = "Initial note",
            Lines =
            [
                new PurchaseRequestLineInputDto { ItemId = _factory.LaptopItem.Id, Quantity = 2m, UnitPrice = 15.50m },
                new PurchaseRequestLineInputDto { ItemId = _factory.MonitorItem.Id, Quantity = 3m, UnitPrice = 10.00m }
            ]
        };

        var createResponse = await _client.PostAsJsonAsync("/api/purchase-requests", createPayload);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        var created = await createResponse.Content.ReadFromJsonAsync<PurchaseRequestDetailsDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal("Draft", created.Status);
        Assert.Equal(61.00m, created.TotalAmount);

        // GET by ID -> 200 OK
        var getResponse = await _client.GetAsync($"/api/purchase-requests/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        // Approve Draft -> 409 Conflict
        var approveDraftResponse = await _client.PostAsync($"/api/purchase-requests/{created.Id}/approve", null);
        Assert.Equal(HttpStatusCode.Conflict, approveDraftResponse.StatusCode);
        var conflictProblem = await approveDraftResponse.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        Assert.Equal(409, conflictProblem?.Status);

        // PUT Draft -> 200 OK
        var updatePayload = new UpdatePurchaseRequestDto
        {
            DepartmentId = _factory.OpsDepartment.Id,
            RequestedBy = "HTTP Tester Updated",
            Note = "Updated note",
            Lines = [new PurchaseRequestLineInputDto { ItemId = _factory.MonitorItem.Id, Quantity = 2m, UnitPrice = 100.00m }]
        };
        var updateResponse = await _client.PutAsJsonAsync($"/api/purchase-requests/{created.Id}", updatePayload);
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<PurchaseRequestDetailsDto>(JsonOptions);
        Assert.Equal(200.00m, updated?.TotalAmount);

        // Submit -> 200 OK
        var submitResponse = await _client.PostAsync($"/api/purchase-requests/{created.Id}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitResponse.StatusCode);
        var submitted = await submitResponse.Content.ReadFromJsonAsync<PurchaseRequestDetailsDto>(JsonOptions);
        Assert.Equal("Submitted", submitted?.Status);

        // Update Submitted -> 409 Conflict
        var updateSubmittedResponse = await _client.PutAsJsonAsync($"/api/purchase-requests/{created.Id}", updatePayload);
        Assert.Equal(HttpStatusCode.Conflict, updateSubmittedResponse.StatusCode);

        // Delete Submitted -> 409 Conflict
        var deleteSubmittedResponse = await _client.DeleteAsync($"/api/purchase-requests/{created.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteSubmittedResponse.StatusCode);

        // Approve Submitted -> 200 OK
        var approveResponse = await _client.PostAsync($"/api/purchase-requests/{created.Id}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approveResponse.StatusCode);
        var approved = await approveResponse.Content.ReadFromJsonAsync<PurchaseRequestDetailsDto>(JsonOptions);
        Assert.Equal("Approved", approved?.Status);
    }

    [Fact]
    public async Task RejectAndDeleteDraft_ReturnExpectedStatusCodesAndPreserveNote()
    {
        // Create & Delete Draft -> 204 No Content
        var draftToDeleteResp = await _client.PostAsJsonAsync("/api/purchase-requests", new CreatePurchaseRequestDto
        {
            DepartmentId = _factory.ItDepartment.Id,
            RequestedBy = "Delete Tester",
            Lines = [new PurchaseRequestLineInputDto { ItemId = _factory.LaptopItem.Id, Quantity = 1m, UnitPrice = 100m }]
        });
        var draftToDelete = await draftToDeleteResp.Content.ReadFromJsonAsync<PurchaseRequestDetailsDto>(JsonOptions);
        var deleteResp = await _client.DeleteAsync($"/api/purchase-requests/{draftToDelete!.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResp.StatusCode);

        // Deleted ID -> 404 Not Found
        var notFoundResp = await _client.GetAsync($"/api/purchase-requests/{draftToDelete.Id}");
        Assert.Equal(HttpStatusCode.NotFound, notFoundResp.StatusCode);

        // Create, Submit, Reject without reason (400), Reject with reason (200)
        var draftResp = await _client.PostAsJsonAsync("/api/purchase-requests", new CreatePurchaseRequestDto
        {
            DepartmentId = _factory.OpsDepartment.Id,
            RequestedBy = "Reject Tester",
            Note = "Original note",
            Lines = [new PurchaseRequestLineInputDto { ItemId = _factory.MonitorItem.Id, Quantity = 1m, UnitPrice = 200m }]
        });
        var draft = await draftResp.Content.ReadFromJsonAsync<PurchaseRequestDetailsDto>(JsonOptions);
        await _client.PostAsync($"/api/purchase-requests/{draft!.Id}/submit", null);

        var badRejectResp = await _client.PostAsJsonAsync(
            $"/api/purchase-requests/{draft.Id}/reject",
            new RejectPurchaseRequestDto { Note = "   " });
        Assert.Equal(HttpStatusCode.BadRequest, badRejectResp.StatusCode);
        var validationProblem = await badRejectResp.Content.ReadFromJsonAsync<ValidationProblemDetails>(JsonOptions);
        Assert.Equal(400, validationProblem?.Status);
        Assert.Contains("Note", validationProblem!.Errors.Keys);

        var okRejectResp = await _client.PostAsJsonAsync(
            $"/api/purchase-requests/{draft.Id}/reject",
            new RejectPurchaseRequestDto { Note = "Over budget" });
        Assert.Equal(HttpStatusCode.OK, okRejectResp.StatusCode);
        var rejected = await okRejectResp.Content.ReadFromJsonAsync<PurchaseRequestDetailsDto>(JsonOptions);
        Assert.Equal("Rejected", rejected?.Status);
        Assert.Equal("Original note\n\nRejection reason: Over budget", rejected?.Note);
    }

    [Fact]
    public async Task GetAll_SupportsSearchFilterPagination_AndValidatesPageAndSize()
    {
        var invalidPageResp = await _client.GetAsync("/api/purchase-requests?page=0&size=10");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPageResp.StatusCode);

        var invalidSizeResp = await _client.GetAsync("/api/purchase-requests?page=1&size=0");
        Assert.Equal(HttpStatusCode.BadRequest, invalidSizeResp.StatusCode);

        await _client.PostAsJsonAsync("/api/purchase-requests", new CreatePurchaseRequestDto
        {
            DepartmentId = _factory.ItDepartment.Id,
            RequestedBy = "Pagination Unique User",
            Lines = [new PurchaseRequestLineInputDto { ItemId = _factory.LaptopItem.Id, Quantity = 1m, UnitPrice = 50m }]
        });

        var pagedResp = await _client.GetAsync(
            $"/api/purchase-requests?search=Pagination%20Unique&status=Draft&departmentId={_factory.ItDepartment.Id}&page=1&size=10");
        Assert.Equal(HttpStatusCode.OK, pagedResp.StatusCode);

        var page = await pagedResp.Content.ReadFromJsonAsync<PagedResponse<PurchaseRequestListItemDto>>(JsonOptions);
        Assert.NotNull(page);
        Assert.Equal(1, page.Page);
        Assert.Equal(10, page.Size);
        Assert.True(page.TotalCount >= 1);
        Assert.True(page.TotalPages >= 1);
        Assert.All(page.Items, item => Assert.Equal("Draft", item.Status));
    }

    [Fact]
    public async Task CorsPolicy_AllowsConfiguredAngularOrigin()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/lookups/departments");
        request.Headers.Add("Origin", "http://localhost:4200");

        var response = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values));
        Assert.Contains("http://localhost:4200", values);
    }

    [Fact]
    public void SwaggerDocument_ExposesAllRequiredEndpointsAndMethods()
    {
        using var scope = _factory.Services.CreateScope();
        var swaggerProvider = scope.ServiceProvider.GetRequiredService<Swashbuckle.AspNetCore.Swagger.ISwaggerProvider>();
        var doc = swaggerProvider.GetSwagger("v1");

        Assert.Contains("/api/lookups/departments", doc.Paths.Keys);
        Assert.Contains("/api/lookups/items", doc.Paths.Keys);
        Assert.Contains("/api/purchase-requests", doc.Paths.Keys);
        Assert.Contains("/api/purchase-requests/{id}", doc.Paths.Keys);
        Assert.Contains("/api/purchase-requests/{id}/submit", doc.Paths.Keys);
        Assert.Contains("/api/purchase-requests/{id}/approve", doc.Paths.Keys);
        Assert.Contains("/api/purchase-requests/{id}/reject", doc.Paths.Keys);
    }
}
