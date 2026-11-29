using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Delivers notifications through a specific channel.
/// </summary>
public interface INotificationChannel
{
    /// <summary>The channel handled by this implementation.</summary>
    NotificationChannel Channel { get; }

    /// <summary>Sends a notification dispatch through the channel.</summary>
    Task SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken = default);
}
