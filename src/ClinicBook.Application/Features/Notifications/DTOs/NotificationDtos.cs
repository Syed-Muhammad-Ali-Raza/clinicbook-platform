using ClinicBook.Domain.Enums;

namespace ClinicBook.Application.Features.Notifications.DTOs;

/// <summary>Notification data returned by the API.</summary>
/// <param name="Id">Notification identifier.</param>
/// <param name="UserId">Recipient user identifier.</param>
/// <param name="Channel">Delivery channel name.</param>
/// <param name="Title">Notification title.</param>
/// <param name="Message">Notification message.</param>
/// <param name="Status">Delivery status name.</param>
/// <param name="CreatedAtUtc">UTC creation timestamp.</param>
/// <param name="SentAtUtc">UTC sent timestamp, if sent.</param>
/// <param name="ReadAtUtc">UTC read timestamp, if read.</param>
/// <param name="RelatedEntityType">Related entity type, if any.</param>
/// <param name="RelatedEntityId">Related entity identifier, if any.</param>
public sealed record NotificationDto(
    Guid Id,
    Guid UserId,
    string Channel,
    string Title,
    string Message,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? SentAtUtc,
    DateTime? ReadAtUtc,
    string? RelatedEntityType,
    Guid? RelatedEntityId);

/// <summary>User notification preference data returned by the API.</summary>
/// <param name="EmailEnabled">Whether email notifications are enabled.</param>
/// <param name="SmsEnabled">Whether SMS notifications are enabled.</param>
/// <param name="InAppEnabled">Whether in-app notifications are enabled.</param>
/// <param name="Reminder24hEnabled">Whether twenty-four-hour reminders are enabled.</param>
/// <param name="Reminder2hEnabled">Whether two-hour reminders are enabled.</param>
public sealed record NotificationPreferenceDto(
    bool EmailEnabled,
    bool SmsEnabled,
    bool InAppEnabled,
    bool Reminder24hEnabled,
    bool Reminder2hEnabled);

/// <summary>Dispatch payload used by notification channels and services.</summary>
/// <param name="UserId">Recipient user identifier.</param>
/// <param name="Title">Notification title.</param>
/// <param name="Message">Notification message.</param>
/// <param name="Channel">Delivery channel.</param>
/// <param name="Email">Recipient email, if available.</param>
/// <param name="PhoneNumber">Recipient phone number, if available.</param>
/// <param name="RelatedEntityType">Related entity type, if any.</param>
/// <param name="RelatedEntityId">Related entity identifier, if any.</param>
public sealed record NotificationDispatch(
    Guid UserId,
    string Title,
    string Message,
    NotificationChannel Channel,
    string? Email = null,
    string? PhoneNumber = null,
    string? RelatedEntityType = null,
    Guid? RelatedEntityId = null);
