using ClinicBook.Api.Hubs;
using ClinicBook.Application.Common.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace ClinicBook.Api.Realtime;

/// <summary>
/// Sends real-time notifications through SignalR.
/// </summary>
public sealed class SignalRRealtimeNotifier : IRealtimeNotifier
{
    private readonly IHubContext<NotificationsHub> _hubContext;

    /// <summary>Initializes the notifier.</summary>
    public SignalRRealtimeNotifier(IHubContext<NotificationsHub> hubContext)
    {
        _hubContext = hubContext;
    }

    /// <inheritdoc />
    public async Task NotifyUserAsync(RealtimeNotification notification, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(notification);
        await _hubContext.Clients
            .Group($"user:{notification.UserId}")
            .SendAsync("notificationReceived", notification, cancellationToken)
            .ConfigureAwait(false);
    }
}
