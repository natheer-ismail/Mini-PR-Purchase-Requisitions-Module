using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;
using MiniPR.Application.DTOs.Common;
using MiniPR.Application.DTOs.PurchaseRequests;
using MiniPR.Application.Exceptions;
using MiniPR.Application.Interfaces.Persistence;
using MiniPR.Application.Interfaces.Services;
using MiniPR.Domain.Entities;
using MiniPR.Domain.Enums;

namespace MiniPR.Application.Services;

/// <summary>
/// الخدمة الرئيسية لإدارة طلبات الشراء، احتساب الإجماليات خادمياً، وضبط انتقالات دورة الاعتماد.
/// </summary>
public sealed class PurchaseRequestService : IPurchaseRequestService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IRequestNumberGenerator _requestNumberGenerator;
    private readonly IValidator<CreatePurchaseRequestDto> _createValidator;
    private readonly IValidator<UpdatePurchaseRequestDto> _updateValidator;
    private readonly IValidator<RejectPurchaseRequestDto> _rejectValidator;

    public PurchaseRequestService(
        IApplicationDbContext dbContext,
        IRequestNumberGenerator requestNumberGenerator,
        IValidator<CreatePurchaseRequestDto> createValidator,
        IValidator<UpdatePurchaseRequestDto> updateValidator,
        IValidator<RejectPurchaseRequestDto> rejectValidator)
    {
        _dbContext = dbContext;
        _requestNumberGenerator = requestNumberGenerator;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _rejectValidator = rejectValidator;
    }

    /// <summary>
    /// إنشاء طلب شراء جديد داخل معاملة واحدة (Transaction) لضمان عدم حفظ بيانات جزئية عند الفشل.
    /// </summary>
    public async Task<PurchaseRequestDetailsDto> CreateAsync(
        CreatePurchaseRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validationResult = await _createValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new Exceptions.ValidationException(validationResult.Errors);
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var requestNo = await _requestNumberGenerator.GenerateAsync(cancellationToken);
            var lines = BuildCalculatedLines(request.Lines);
            var totalAmount = CalculateTotalAmount(lines);

            var purchaseRequest = new PurchaseRequest
            {
                RequestNo = requestNo,
                DepartmentId = request.DepartmentId,
                RequestedBy = request.RequestedBy.Trim(),
                Status = PurchaseRequestStatus.Draft,
                TotalAmount = totalAmount,
                Note = NormalizeOptionalText(request.Note),
                CreatedAt = DateTimeOffset.UtcNow,
                Lines = lines
            };

            _dbContext.PurchaseRequests.Add(purchaseRequest);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(purchaseRequest.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    /// <summary>
    /// تحديث طلب في حالة مسودة واستبدال أسطره وإعادة احتساب الإجماليات داخل معاملة واحدة.
    /// </summary>
    public async Task<PurchaseRequestDetailsDto> UpdateAsync(
        int id,
        UpdatePurchaseRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var existing = await _dbContext.PurchaseRequests
                .Include(pr => pr.Lines)
                .FirstOrDefaultAsync(pr => pr.Id == id, cancellationToken);

            if (existing is null)
            {
                throw new NotFoundException(nameof(PurchaseRequest), id);
            }

            if (existing.Status != PurchaseRequestStatus.Draft)
            {
                throw new BusinessRuleException(
                    $"Purchase request '{existing.RequestNo}' cannot be updated because its status is '{existing.Status}'. Only Draft requests can be edited.");
            }

            var validationResult = await _updateValidator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                throw new Exceptions.ValidationException(validationResult.Errors);
            }

            var newLines = BuildCalculatedLines(request.Lines);
            var totalAmount = CalculateTotalAmount(newLines);

            existing.DepartmentId = request.DepartmentId;
            existing.RequestedBy = request.RequestedBy.Trim();
            existing.Note = NormalizeOptionalText(request.Note);
            existing.TotalAmount = totalAmount;

            _dbContext.PurchaseRequestLines.RemoveRange(existing.Lines);
            existing.Lines = newLines;

            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return await GetByIdAsync(existing.Id, cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        } 
    }

    /// <summary>
    /// حذف طلب مسودة فقط؛ تُحذف أسطره تلقائياً عبر علاقة ON DELETE CASCADE في قاعدة البيانات.
    /// </summary>
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var existing = await _dbContext.PurchaseRequests
            .FirstOrDefaultAsync(pr => pr.Id == id, cancellationToken);

        if (existing is null)
        {
            throw new NotFoundException(nameof(PurchaseRequest), id);
        }

        if (existing.Status != PurchaseRequestStatus.Draft)
        {
            throw new BusinessRuleException(
                $"Purchase request '{existing.RequestNo}' cannot be deleted because its status is '{existing.Status}'. Only Draft requests can be deleted.");
        }

        _dbContext.PurchaseRequests.Remove(existing);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// جلب تفاصيل الطلب مع ترتيب الأسطر تصاعدياً حسب المعرّف للحفاظ على ترتيب الإدخال.
    /// </summary>
    public async Task<PurchaseRequestDetailsDto> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var dto = await _dbContext.PurchaseRequests
            .AsNoTracking()
            .Where(pr => pr.Id == id)
            .Select(pr => new PurchaseRequestDetailsDto
            {
                Id = pr.Id,
                RequestNo = pr.RequestNo,
                DepartmentId = pr.DepartmentId,
                DepartmentName = pr.Department.Name,
                RequestedBy = pr.RequestedBy,
                Status = pr.Status.ToString(),
                TotalAmount = pr.TotalAmount,
                Note = pr.Note,
                CreatedAt = pr.CreatedAt,
                Lines = pr.Lines
                    .OrderBy(l => l.Id)
                    .Select(l => new PurchaseRequestLineDto
                    {
                        Id = l.Id,
                        ItemId = l.ItemId,
                        ItemCode = l.Item.Code,
                        ItemName = l.Item.Name,
                        Unit = l.Item.Unit,
                        Quantity = l.Quantity,
                        UnitPrice = l.UnitPrice,
                        LineTotal = l.LineTotal
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (dto is null)
        {
            throw new NotFoundException(nameof(PurchaseRequest), id);
        }

        return dto;
    }

    /// <summary>
    /// تنفيذ البحث والتصفية والترقيم مباشرة في PostgreSQL مع التحقق من صحة رقم وحجم الصفحة.
    /// </summary>
    public async Task<PagedResponse<PurchaseRequestListItemDto>> GetAllAsync(
        PurchaseRequestQueryDto? query = null,
        CancellationToken cancellationToken = default)
    {
        query ??= new PurchaseRequestQueryDto();

        var paginationErrors = new List<ValidationFailure>();
        if (query.Page <= 0)
        {
            paginationErrors.Add(new ValidationFailure(nameof(query.Page), "Page must be greater than zero."));
        }

        if (query.Size <= 0)
        {
            paginationErrors.Add(new ValidationFailure(nameof(query.Size), "Size must be greater than zero."));
        }

        if (paginationErrors.Count > 0)
        {
            throw new Exceptions.ValidationException(paginationErrors);
        }

        var dbQuery = _dbContext.SearchPurchaseRequests(query.Search).AsNoTracking();

        if (query.Status.HasValue)
        {
            dbQuery = dbQuery.Where(pr => pr.Status == query.Status.Value);
        }

        if (query.DepartmentId.HasValue)
        {
            dbQuery = dbQuery.Where(pr => pr.DepartmentId == query.DepartmentId.Value);
        }

        var totalCount = await dbQuery.CountAsync(cancellationToken);

        var items = await dbQuery
            .OrderByDescending(pr => pr.CreatedAt)
            .Skip((query.Page - 1) * query.Size)
            .Take(query.Size)
            .Select(pr => new PurchaseRequestListItemDto
            {
                Id = pr.Id,
                RequestNo = pr.RequestNo,
                DepartmentName = pr.Department.Name,
                RequestedBy = pr.RequestedBy,
                Status = pr.Status.ToString(),
                LineCount = pr.Lines.Count,
                TotalAmount = pr.TotalAmount,
                CreatedAt = pr.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new PagedResponse<PurchaseRequestListItemDto>
        {
            Items = items,
            Page = query.Page,
            Size = query.Size,
            TotalCount = totalCount
        };
    }

    /// <summary>
    /// إرسال الطلب للاعتماد باستخدام تحديث شرطي ذري يمنع نجاح محاولتين متزامنتين على نفس الطلب.
    /// </summary>
    public async Task<PurchaseRequestDetailsDto> SubmitAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        // Conditional atomic update prevents concurrent transitions from succeeding twice.
        var transitioned = await _dbContext.TryTransitionStatusAsync(
            id,
            expectedStatus: PurchaseRequestStatus.Draft,
            newStatus: PurchaseRequestStatus.Submitted,
            cancellationToken: cancellationToken);

        if (!transitioned)
        {
            await ThrowTransitionFailureAsync(
                id,
                expectedStatus: PurchaseRequestStatus.Draft,
                actionName: "submitted",
                cancellationToken);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    /// <summary>
    /// اعتماد طلب مُرسل فقط عبر تحديث شرطي آمن للتزامن (Submitted -> Approved).
    /// </summary>
    public async Task<PurchaseRequestDetailsDto> ApproveAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var transitioned = await _dbContext.TryTransitionStatusAsync(
            id,
            expectedStatus: PurchaseRequestStatus.Submitted,
            newStatus: PurchaseRequestStatus.Approved,
            cancellationToken: cancellationToken);

        if (!transitioned)
        {
            await ThrowTransitionFailureAsync(
                id,
                expectedStatus: PurchaseRequestStatus.Submitted,
                actionName: "approved",
                cancellationToken);
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    /// <summary>
    /// رفض طلب مُرسل وحفظ سبب الرفض مع الحفاظ على الملاحظة السابقة ضمن عملية تحديث ذرية واحدة.
    /// </summary>
    public async Task<PurchaseRequestDetailsDto> RejectAsync(
        int id,
        RejectPurchaseRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validationResult = await _rejectValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            throw new Exceptions.ValidationException(validationResult.Errors);
        }

        var existing = await _dbContext.PurchaseRequests
            .AsNoTracking()
            .Where(pr => pr.Id == id)
            .Select(pr => new { pr.RequestNo, pr.Status, pr.Note })
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null)
        {
            throw new NotFoundException(nameof(PurchaseRequest), id);
        }

        if (existing.Status != PurchaseRequestStatus.Submitted)
        {
            throw new BusinessRuleException(
                $"Purchase request '{existing.RequestNo}' cannot be rejected because its status is '{existing.Status}'. Only Submitted requests can be rejected.");
        }

        var updatedNote = AppendRejectionReason(existing.Note, request.Note.Trim());

        var transitioned = await _dbContext.TryTransitionStatusAsync(
            id,
            expectedStatus: PurchaseRequestStatus.Submitted,
            newStatus: PurchaseRequestStatus.Rejected,
            updatedNote: updatedNote,
            updateNote: true,
            cancellationToken: cancellationToken);

        if (!transitioned)
        {
            throw new BusinessRuleException(
                $"Purchase request '{existing.RequestNo}' could not be rejected because its status was modified concurrently.");
        }

        return await GetByIdAsync(id, cancellationToken);
    }

    private async Task ThrowTransitionFailureAsync(
        int id,
        PurchaseRequestStatus expectedStatus,
        string actionName,
        CancellationToken cancellationToken)
    {
        var existing = await _dbContext.PurchaseRequests
            .AsNoTracking()
            .Where(pr => pr.Id == id)
            .Select(pr => new { pr.RequestNo, pr.Status })
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is null)
        {
            throw new NotFoundException(nameof(PurchaseRequest), id);
        }

        throw new BusinessRuleException(
            $"Purchase request '{existing.RequestNo}' cannot be {actionName} because its status is '{existing.Status}'. Only {expectedStatus} requests can be {actionName}.");
    }

    private static List<PurchaseRequestLine> BuildCalculatedLines(IEnumerable<PurchaseRequestLineInputDto> lineInputs)
    {
        var lines = new List<PurchaseRequestLine>();

        foreach (var input in lineInputs)
        {
            var lineTotal = CalculateLineTotal(input.Quantity, input.UnitPrice);
            lines.Add(new PurchaseRequestLine
            {
                ItemId = input.ItemId,
                Quantity = input.Quantity,
                UnitPrice = input.UnitPrice,
                LineTotal = lineTotal
            });
        }

        return lines;
    }

    /// <summary>
    /// حساب إجمالي السطر وتقريبه لمنزلتين عشريتين باستخدام MidpointRounding.AwayFromZero.
    /// </summary>
    private static decimal CalculateLineTotal(decimal quantity, decimal unitPrice)
    {
        return Math.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
    }

    private static decimal CalculateTotalAmount(IEnumerable<PurchaseRequestLine> lines)
    {
        decimal sum = 0m;
        foreach (var line in lines)
        {
            sum += line.LineTotal;
        }

        return Math.Round(sum, 2, MidpointRounding.AwayFromZero);
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    /// <summary>
    /// إلحاق سبب الرفض بالملاحظة السابقة دون مسحها، أو إنشاؤها مباشرة إذا لم توجد ملاحظة سابقة.
    /// </summary>
    private static string AppendRejectionReason(string? existingNote, string rejectionReason)
    {
        if (string.IsNullOrWhiteSpace(existingNote))
        {
            return $"Rejection reason: {rejectionReason}";
        }

        return $"{existingNote.TrimEnd()}\n\nRejection reason: {rejectionReason}";
    }
}
