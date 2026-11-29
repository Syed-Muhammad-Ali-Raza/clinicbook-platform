using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Queries.GetMyNotificationPreferences;

/// <summary>
/// Returns the current user's notification preferences, creating defaults if missing.
/// </summary>
public sealed class GetMyNotificationPreferencesQueryHandler
    : IRequestHandler<GetMyNotificationPreferencesQuery, Result<NotificationPreferenceDto>>
{
    private readonly IRepository<NotificationPreference> _preferences;
    private readonly ICurrentUser _currentUser;

    /// <summary>Initializes the handler.</summary>
    public GetMyNotificationPreferencesQueryHandler(IRepository<NotificationPreference> preferences, ICurrentUser currentUser)
    {
        _preferences = preferences;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<Result<NotificationPreferenceDto>> Handle(
        GetMyNotificationPreferencesQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
        {
            return Result<NotificationPreferenceDto>.Failure(
                new Error("Notification.Unauthenticated", "Authentication is required.", ErrorType.Unauthorized));
        }

        var userId = _currentUser.UserId.Value;
        var existing = await _preferences.ListAsync(
            new NotificationSpecifications.PreferencesForUser(userId),
            cancellationToken).ConfigureAwait(false);
        var preference = existing.Count > 0 ? existing[0] : NotificationPreference.Create(userId);
        return Result<NotificationPreferenceDto>.Success(NotificationMapper.ToDto(preference));
    }
}
