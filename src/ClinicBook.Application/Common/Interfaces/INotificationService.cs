using ClinicBook.Application.Features.Notifications.DTOs;

namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Dispatches notifications through configured channels.
/// </summary>
public interface INotificationService
{
    /// <summary>Dispatches a notification.</summary>
    Task DispatchAsync(NotificationDispatch dispatch, CancellationToken cancellationToken = default);
}
