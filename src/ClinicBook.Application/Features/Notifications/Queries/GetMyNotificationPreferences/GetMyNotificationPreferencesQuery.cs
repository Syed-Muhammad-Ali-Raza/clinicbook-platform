using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Queries.GetMyNotificationPreferences;

/// <summary>Gets notification preferences for the current user.</summary>
public sealed record GetMyNotificationPreferencesQuery : IRequest<Result<NotificationPreferenceDto>>;
