using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Queries.ListMyNotifications;

/// <summary>Lists notifications for the current user.</summary>
public sealed record ListMyNotificationsQuery : PagedQuery, IRequest<Result<PagedResult<NotificationDto>>>;
