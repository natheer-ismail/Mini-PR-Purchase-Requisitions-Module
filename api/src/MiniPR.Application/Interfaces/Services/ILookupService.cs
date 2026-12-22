using MiniPR.Application.DTOs.Lookups;

namespace MiniPR.Application.Interfaces.Services;

public interface ILookupService
{
    Task<IReadOnlyList<DepartmentLookupDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ItemLookupDto>> GetItemsAsync(string? search = null, CancellationToken cancellationToken = default);
}
