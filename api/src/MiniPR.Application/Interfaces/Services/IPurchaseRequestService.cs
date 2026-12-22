using MiniPR.Application.DTOs.Common;
using MiniPR.Application.DTOs.PurchaseRequests;

namespace MiniPR.Application.Interfaces.Services;

public interface IPurchaseRequestService
{
    Task<PurchaseRequestDetailsDto> CreateAsync(CreatePurchaseRequestDto request, CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailsDto> UpdateAsync(int id, UpdatePurchaseRequestDto request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailsDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<PagedResponse<PurchaseRequestListItemDto>> GetAllAsync(PurchaseRequestQueryDto? query = null, CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailsDto> SubmitAsync(int id, CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailsDto> ApproveAsync(int id, CancellationToken cancellationToken = default);

    Task<PurchaseRequestDetailsDto> RejectAsync(int id, RejectPurchaseRequestDto request, CancellationToken cancellationToken = default);
}
