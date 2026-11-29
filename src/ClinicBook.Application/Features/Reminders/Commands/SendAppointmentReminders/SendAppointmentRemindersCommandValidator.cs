using FluentValidation;

namespace ClinicBook.Application.Features.Reminders.Commands.SendAppointmentReminders;

/// <summary>Validates reminder dispatch requests.</summary>
public sealed class SendAppointmentRemindersCommandValidator : AbstractValidator<SendAppointmentRemindersCommand>
{
    /// <summary>Initializes the validator. The command intentionally has no input.</summary>
    public SendAppointmentRemindersCommandValidator()
    {
    }
}
