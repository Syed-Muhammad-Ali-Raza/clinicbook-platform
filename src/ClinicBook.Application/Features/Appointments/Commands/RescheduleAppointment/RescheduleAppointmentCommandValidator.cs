using FluentValidation;

namespace ClinicBook.Application.Features.Appointments.Commands.RescheduleAppointment;

/// <summary>Validates reschedule requests.</summary>
public sealed class RescheduleAppointmentCommandValidator : AbstractValidator<RescheduleAppointmentCommand>
{
    /// <summary>Initializes the validator.</summary>
    public RescheduleAppointmentCommandValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.StartUtc).NotEmpty();
    }
}
