using FluentValidation;

namespace ClinicBook.Application.Features.Notifications.Commands.UpdateNotificationPreferences;

/// <summary>Validates notification preference updates.</summary>
public sealed class UpdateNotificationPreferencesCommandValidator : AbstractValidator<UpdateNotificationPreferencesCommand>
{
    /// <summary>Initializes the validator. Boolean payload has no additional constraints.</summary>
    public UpdateNotificationPreferencesCommandValidator()
    {
    }
}
