using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Commands.MarkNotificationRead;

/// <summary>
/// Marks a current user's notification as read.
/// </summary>
public sealed class MarkNotificationReadCommandHandler : IRequestHandler<MarkNotificationReadCommand, Result>
{
    private readonly IRepository<Notification> _notifications;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;

    /// <summary>Initializes the handler.</summary>
    public MarkNotificationReadCommandHandler(
        IRepository<Notification> notifications,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock)
    {
        _notifications = notifications;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(MarkNotificationReadCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
        {
            return Result.Failure(new Error("Notification.Unauthenticated", "Authentication is required.", ErrorType.Unauthorized));
        }

        var notification = await _notifications.GetByIdAsync(request.NotificationId, cancellationToken).ConfigureAwait(false);
        if (notification is null)
        {
            return Result.Failure(new Error("Notification.NotFound", "Notification was not found.", ErrorType.NotFound));
        }

        if (notification.UserId != _currentUser.UserId.Value)
        {
            return Result.Failure(new Error("Notification.Forbidden", "You cannot access this notification.", ErrorType.Forbidden));
        }

        notification.MarkRead(NormalizeUtc(_clock.UtcNow));
        _notifications.Update(notification);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
