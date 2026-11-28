using FluentValidation;

namespace ClinicBook.Application.Features.Appointments.Commands.HoldAppointment;

/// <summary>Validates slot hold requests.</summary>
public sealed class HoldAppointmentCommandValidator : AbstractValidator<HoldAppointmentCommand>
{
    /// <summary>Initializes the validator.</summary>
    public HoldAppointmentCommandValidator()
    {
        RuleFor(x => x.ProviderId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.StartUtc).NotEmpty();
        RuleFor(x => x.IdempotencyKey).MaximumLength(200).When(x => x.IdempotencyKey is not null);
    }
}
