using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Commands.MarkNotificationRead;

/// <summary>
/// Marks a notification as read for the current user.
/// </summary>
/// <param name="NotificationId">Notification identifier.</param>
public sealed record MarkNotificationReadCommand(Guid NotificationId) : IRequest<Result>, ITransactionalCommand;
