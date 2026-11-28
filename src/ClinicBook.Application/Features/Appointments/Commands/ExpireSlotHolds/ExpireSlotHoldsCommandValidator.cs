using FluentValidation;

namespace ClinicBook.Application.Features.Appointments.Commands.ExpireSlotHolds;

/// <summary>Validates hold-expiry requests.</summary>
public sealed class ExpireSlotHoldsCommandValidator : AbstractValidator<ExpireSlotHoldsCommand>
{
    /// <summary>Initializes the validator. The command intentionally has no input.</summary>
    public ExpireSlotHoldsCommandValidator()
    {
    }
}
