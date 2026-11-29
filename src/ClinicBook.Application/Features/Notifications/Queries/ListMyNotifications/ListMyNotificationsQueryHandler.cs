using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Queries.ListMyNotifications;

/// <summary>
/// Returns paged notifications for the current user.
/// </summary>
public sealed class ListMyNotificationsQueryHandler
    : IRequestHandler<ListMyNotificationsQuery, Result<PagedResult<NotificationDto>>>
{
    private readonly IRepository<Notification> _notifications;
    private readonly ICurrentUser _currentUser;

    /// <summary>Initializes the handler.</summary>
    public ListMyNotificationsQueryHandler(IRepository<Notification> notifications, ICurrentUser currentUser)
    {
        _notifications = notifications;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<NotificationDto>>> Handle(
        ListMyNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
        {
            return Result<PagedResult<NotificationDto>>.Failure(
                new Error("Notification.Unauthenticated", "Authentication is required.", ErrorType.Unauthorized));
        }

        var userId = _currentUser.UserId.Value;
        var spec = new PagedNotificationsForUser(userId, request.Skip, request.PageSize);
        var items = await _notifications.ListAsync(spec, cancellationToken).ConfigureAwait(false);
        var total = await _notifications.CountAsync(
            new NotificationSpecifications.NotificationsForUser(userId),
            cancellationToken).ConfigureAwait(false);

        return Result<PagedResult<NotificationDto>>.Success(new PagedResult<NotificationDto>(
            items.Select(NotificationMapper.ToDto).ToList(),
            total,
            request.Page,
            request.PageSize));
    }

    private sealed class PagedNotificationsForUser : Specification<Notification>
    {
        public PagedNotificationsForUser(Guid userId, int skip, int take)
        {
            Criteria = n => n.UserId == userId && !n.IsDeleted;
            ApplyOrderByDescending(n => n.CreatedAtUtc);
            ApplyPaging(skip, take);
        }
    }
}
