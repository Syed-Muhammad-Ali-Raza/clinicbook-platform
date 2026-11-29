using FluentValidation;

namespace ClinicBook.Application.Features.Notifications.Commands.MarkNotificationRead;

/// <summary>Validates mark-read requests.</summary>
public sealed class MarkNotificationReadCommandValidator : AbstractValidator<MarkNotificationReadCommand>
{
    /// <summary>Initializes the validator.</summary>
    public MarkNotificationReadCommandValidator()
    {
        RuleFor(x => x.NotificationId).NotEmpty();
    }
}
