using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Commands.UpdateNotificationPreferences;

/// <summary>
/// Updates the current user's notification preferences.
/// </summary>
/// <param name="EmailEnabled">Whether email notifications are enabled.</param>
/// <param name="SmsEnabled">Whether SMS notifications are enabled.</param>
/// <param name="InAppEnabled">Whether in-app notifications are enabled.</param>
/// <param name="Reminder24hEnabled">Whether twenty-four-hour reminders are enabled.</param>
/// <param name="Reminder2hEnabled">Whether two-hour reminders are enabled.</param>
public sealed record UpdateNotificationPreferencesCommand(
    bool EmailEnabled,
    bool SmsEnabled,
    bool InAppEnabled,
    bool Reminder24hEnabled,
    bool Reminder2hEnabled) : IRequest<Result<NotificationPreferenceDto>>, ITransactionalCommand;
