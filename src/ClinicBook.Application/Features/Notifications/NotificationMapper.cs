using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Entities;

namespace ClinicBook.Application.Features.Notifications;

/// <summary>Maps notification entities to API DTOs.</summary>
public static class NotificationMapper
{
    /// <summary>Maps a notification entity to its DTO.</summary>
    public static NotificationDto ToDto(Notification notification)
        => new(
            notification.Id,
            notification.UserId,
            notification.Channel.ToString(),
            notification.Title,
            notification.Message,
            notification.Status.ToString(),
            notification.CreatedAtUtc,
            notification.SentAtUtc,
            notification.ReadAtUtc,
            notification.RelatedEntityType,
            notification.RelatedEntityId);

    /// <summary>Maps notification preferences to their DTO.</summary>
    public static NotificationPreferenceDto ToDto(NotificationPreference preference)
        => new(
            preference.EmailEnabled,
            preference.SmsEnabled,
            preference.InAppEnabled,
            preference.Reminder24hEnabled,
            preference.Reminder2hEnabled);
}
