using FluentValidation;
using MiniPR.Application.DTOs.PurchaseRequests;

namespace MiniPR.Application.Validators;

public sealed class PurchaseRequestLineInputValidator : AbstractValidator<PurchaseRequestLineInputDto>
{
    public PurchaseRequestLineInputValidator()
    {
        RuleFor(x => x.ItemId)
            .GreaterThan(0)
            .WithMessage("ItemId must be greater than zero.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0m)
            .WithMessage("Quantity must be greater than zero.");

        RuleFor(x => x.UnitPrice)
            .GreaterThan(0m)
            .WithMessage("UnitPrice must be greater than zero.");
    }
}
