using FluentValidation;

namespace ClinicBook.Application.Features.Appointments.Commands.CancelAppointment;

/// <summary>Validates cancellation requests.</summary>
public sealed class CancelAppointmentCommandValidator : AbstractValidator<CancelAppointmentCommand>
{
    /// <summary>Initializes the validator.</summary>
    public CancelAppointmentCommandValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.Reason).MaximumLength(1000).When(x => x.Reason is not null);
    }
}
