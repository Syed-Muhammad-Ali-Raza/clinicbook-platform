using FluentValidation;

namespace ClinicBook.Application.Features.Payments.Commands.CreateCheckout;

/// <summary>Validates checkout creation requests.</summary>
public sealed class CreateCheckoutCommandValidator : AbstractValidator<CreateCheckoutCommand>
{
    /// <summary>Initializes the validator.</summary>
    public CreateCheckoutCommandValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(200);
    }
}
