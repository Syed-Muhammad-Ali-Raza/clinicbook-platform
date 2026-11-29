namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Real-time notification payload sent to connected clients.
/// </summary>
/// <param name="Id">Notification identifier.</param>
/// <param name="UserId">Recipient user identifier.</param>
/// <param name="Title">Notification title.</param>
/// <param name="Message">Notification message.</param>
/// <param name="CreatedAtUtc">UTC creation timestamp.</param>
/// <param name="RelatedEntityType">Related entity type, if any.</param>
/// <param name="RelatedEntityId">Related entity identifier, if any.</param>
public sealed record RealtimeNotification(
    Guid Id,
    Guid UserId,
    string Title,
    string Message,
    DateTime CreatedAtUtc,
    string? RelatedEntityType,
    Guid? RelatedEntityId);

/// <summary>
/// Sends real-time notifications to connected users.
/// </summary>
public interface IRealtimeNotifier
{
    /// <summary>Notifies a user in real time.</summary>
    Task NotifyUserAsync(RealtimeNotification notification, CancellationToken cancellationToken = default);
}
