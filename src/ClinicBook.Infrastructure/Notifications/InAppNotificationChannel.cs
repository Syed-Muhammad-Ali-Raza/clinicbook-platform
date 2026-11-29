using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Infrastructure.Notifications;

/// <summary>
/// Sends notification dispatches through real-time in-app delivery.
/// </summary>
public sealed class InAppNotificationChannel : INotificationChannel
{
    private readonly IRealtimeNotifier _realtimeNotifier;
    private readonly IClock _clock;

    /// <summary>Initializes the channel.</summary>
    public InAppNotificationChannel(IRealtimeNotifier realtimeNotifier, IClock clock)
    {
        _realtimeNotifier = realtimeNotifier;
        _clock = clock;
    }

    /// <inheritdoc />
    public NotificationChannel Channel => NotificationChannel.InApp;

    /// <inheritdoc />
    public async Task SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken = default)
    {
        var nowUtc = _clock.UtcNow.Kind == DateTimeKind.Utc
            ? _clock.UtcNow
            : DateTime.SpecifyKind(_clock.UtcNow, DateTimeKind.Utc);

        await _realtimeNotifier.NotifyUserAsync(
            new RealtimeNotification(
                Guid.NewGuid(),
                dispatch.UserId,
                dispatch.Title,
                dispatch.Message,
                nowUtc,
                dispatch.RelatedEntityType,
                dispatch.RelatedEntityId),
            cancellationToken).ConfigureAwait(false);
    }
}
