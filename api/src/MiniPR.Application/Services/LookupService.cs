using Microsoft.EntityFrameworkCore;
using MiniPR.Application.DTOs.Lookups;
using MiniPR.Application.Interfaces.Persistence;
using MiniPR.Application.Interfaces.Services;

namespace MiniPR.Application.Services;

/// <summary>
/// خدمة توفير القوائم المرجعية للأقسام والأصناف مع البحث غير الحساس لحالة الأحرف في قاعدة البيانات.
/// </summary>
public sealed class LookupService : ILookupService
{
    private readonly IApplicationDbContext _dbContext;

    public LookupService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<DepartmentLookupDto>> GetDepartmentsAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentLookupDto
            {
                Id = d.Id,
                Code = d.Code,
                Name = d.Name
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ItemLookupDto>> GetItemsAsync(
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.SearchItems(search)
            .AsNoTracking()
            .OrderBy(i => i.Code)
            .Select(i => new ItemLookupDto
            {
                Id = i.Id,
                Code = i.Code,
                Name = i.Name,
                Unit = i.Unit,
                EstimatedPrice = i.EstimatedPrice
            })
            .ToListAsync(cancellationToken);
    }
}
