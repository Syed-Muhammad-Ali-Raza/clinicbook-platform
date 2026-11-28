using FluentValidation;

namespace ClinicBook.Application.Features.Appointments.Commands.ConfirmAppointment;

/// <summary>Validates confirmation requests.</summary>
public sealed class ConfirmAppointmentCommandValidator : AbstractValidator<ConfirmAppointmentCommand>
{
    /// <summary>Initializes the validator.</summary>
    public ConfirmAppointmentCommandValidator()
        => RuleFor(x => x.AppointmentId).NotEmpty();
}
