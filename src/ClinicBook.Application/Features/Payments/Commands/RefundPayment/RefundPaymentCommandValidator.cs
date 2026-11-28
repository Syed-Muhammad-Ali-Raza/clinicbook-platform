using FluentValidation;

namespace ClinicBook.Application.Features.Payments.Commands.RefundPayment;

/// <summary>Validates refund requests.</summary>
public sealed class RefundPaymentCommandValidator : AbstractValidator<RefundPaymentCommand>
{
    /// <summary>Initializes the validator.</summary>
    public RefundPaymentCommandValidator()
    {
        RuleFor(x => x.PaymentId).NotEmpty();
        RuleFor(x => x.AmountMinor).GreaterThan(0).When(x => x.AmountMinor.HasValue);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
