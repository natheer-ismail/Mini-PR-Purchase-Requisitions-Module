using FluentValidation;
using Microsoft.EntityFrameworkCore;
using MiniPR.Application.DTOs.PurchaseRequests;
using MiniPR.Application.Interfaces.Persistence;

namespace MiniPR.Application.Validators;

public sealed class UpdatePurchaseRequestValidator : AbstractValidator<UpdatePurchaseRequestDto>
{
    private readonly IApplicationDbContext _dbContext;

    public UpdatePurchaseRequestValidator(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;

        RuleFor(x => x.DepartmentId)
            .GreaterThan(0)
            .WithMessage("DepartmentId must be greater than zero.")
            .DependentRules(() =>
            {
                RuleFor(x => x.DepartmentId)
                    .MustAsync(DepartmentExistsAsync)
                    .WithMessage(x => $"Department with ID '{x.DepartmentId}' does not exist.");
            });

        RuleFor(x => x.RequestedBy)
            .Must(v => !string.IsNullOrWhiteSpace(v))
            .WithMessage("RequestedBy is required.")
            .MaximumLength(100)
            .WithMessage("RequestedBy cannot exceed 100 characters.");

        RuleFor(x => x.Lines)
            .NotNull()
            .WithMessage("At least one request line is required.")
            .NotEmpty()
            .WithMessage("At least one request line is required.");

        RuleForEach(x => x.Lines)
            .SetValidator(new PurchaseRequestLineInputValidator());

        RuleFor(x => x.Lines)
            .CustomAsync(ValidateItemsExistAsync);
    }

    private Task<bool> DepartmentExistsAsync(int departmentId, CancellationToken cancellationToken)
    {
        return _dbContext.Departments
            .AsNoTracking()
            .AnyAsync(d => d.Id == departmentId, cancellationToken);
    }

    private async Task ValidateItemsExistAsync(
        List<PurchaseRequestLineInputDto>? lines,
        ValidationContext<UpdatePurchaseRequestDto> context,
        CancellationToken cancellationToken)
    {
        if (lines is null || lines.Count == 0)
        {
            return;
        }

        var distinctItemIds = lines
            .Select(l => l.ItemId)
            .Where(id => id > 0)
            .Distinct()
            .ToList();

        if (distinctItemIds.Count == 0)
        {
            return;
        }

        var existingItemIds = (await _dbContext.Items
            .AsNoTracking()
            .Where(i => distinctItemIds.Contains(i.Id))
            .Select(i => i.Id)
            .ToListAsync(cancellationToken))
            .ToHashSet();

        for (var i = 0; i < lines.Count; i++)
        {
            var itemId = lines[i].ItemId;
            if (itemId > 0 && !existingItemIds.Contains(itemId))
            {
                context.AddFailure($"Lines[{i}].ItemId", $"Item with ID '{itemId}' does not exist.");
            }
        }
    }
}
