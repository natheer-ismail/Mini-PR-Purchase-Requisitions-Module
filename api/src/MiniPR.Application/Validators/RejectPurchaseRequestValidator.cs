using FluentValidation;
using MiniPR.Application.DTOs.PurchaseRequests;

namespace MiniPR.Application.Validators;

public sealed class RejectPurchaseRequestValidator : AbstractValidator<RejectPurchaseRequestDto>
{
    public RejectPurchaseRequestValidator()
    {
        RuleFor(x => x.Note)
            .Must(v => !string.IsNullOrWhiteSpace(v))
            .WithMessage("Rejection reason is required.");
    }
}
