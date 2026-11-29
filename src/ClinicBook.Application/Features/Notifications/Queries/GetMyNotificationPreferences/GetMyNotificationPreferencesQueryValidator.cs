using FluentValidation;

namespace ClinicBook.Application.Features.Notifications.Queries.GetMyNotificationPreferences;

/// <summary>Validates notification preference requests.</summary>
public sealed class GetMyNotificationPreferencesQueryValidator : AbstractValidator<GetMyNotificationPreferencesQuery>
{
    /// <summary>Initializes the validator. The query intentionally has no input.</summary>
    public GetMyNotificationPreferencesQueryValidator()
    {
    }
}
