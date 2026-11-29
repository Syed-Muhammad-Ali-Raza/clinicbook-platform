using ClinicBook.Domain.Common;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// A notification delivered to a user through a configured channel.
/// </summary>
public sealed class Notification : AuditableEntity
{
    /// <summary>Recipient user identifier.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Delivery channel.</summary>
    public NotificationChannel Channel { get; private set; }

    /// <summary>Notification title.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Notification message body.</summary>
    public string Message { get; private set; } = string.Empty;

    /// <summary>Current delivery status.</summary>
    public NotificationStatus Status { get; private set; } = NotificationStatus.Pending;

    /// <summary>UTC time the notification was sent.</summary>
    public DateTime? SentAtUtc { get; private set; }

    /// <summary>UTC time the notification was read.</summary>
    public DateTime? ReadAtUtc { get; private set; }

    /// <summary>Related entity type, if any.</summary>
    public string? RelatedEntityType { get; private set; }

    /// <summary>Related entity identifier, if any.</summary>
    public Guid? RelatedEntityId { get; private set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Creates a pending notification.</summary>
    public static Notification Create(
        Guid userId,
        NotificationChannel channel,
        string title,
        string message,
        string? relatedEntityType = null,
        Guid? relatedEntityId = null)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        return new Notification
        {
            UserId = userId,
            Channel = channel,
            Title = title.Trim(),
            Message = message.Trim(),
            Status = NotificationStatus.Pending,
            RelatedEntityType = string.IsNullOrWhiteSpace(relatedEntityType) ? null : relatedEntityType.Trim(),
            RelatedEntityId = relatedEntityId
        };
    }

    /// <summary>Marks the notification as sent.</summary>
    public void MarkSent(DateTime nowUtc)
    {
        Status = NotificationStatus.Sent;
        SentAtUtc = NormalizeUtc(nowUtc);
    }

    /// <summary>Marks the notification as failed.</summary>
    public void MarkFailed()
    {
        Status = NotificationStatus.Failed;
    }

    /// <summary>Marks the notification as read.</summary>
    public void MarkRead(DateTime nowUtc)
    {
        ReadAtUtc ??= NormalizeUtc(nowUtc);
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
