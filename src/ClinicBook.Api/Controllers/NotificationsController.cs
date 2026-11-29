using ClinicBook.Application.Features.Notifications.Commands.MarkNotificationRead;
using ClinicBook.Application.Features.Notifications.Commands.UpdateNotificationPreferences;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Application.Features.Notifications.Queries.GetMyNotificationPreferences;
using ClinicBook.Application.Features.Notifications.Queries.ListMyNotifications;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Notification endpoints for the authenticated user.
/// </summary>
[Route("api/v1/notifications")]
public sealed class NotificationsController(IMediator mediator) : ApiControllerBase(mediator)
{
    /// <summary>Lists the current user's notifications.</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => ToActionResult(await Mediator.Send(
            new ListMyNotificationsQuery { Page = page, PageSize = pageSize },
            cancellationToken).ConfigureAwait(false));

    /// <summary>Gets the current user's notification preferences.</summary>
    [HttpGet("preferences")]
    public async Task<IActionResult> GetPreferences(CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new GetMyNotificationPreferencesQuery(), cancellationToken).ConfigureAwait(false));

    /// <summary>Updates the current user's notification preferences.</summary>
    [HttpPut("preferences")]
    [EnableRateLimiting("notifications")]
    public async Task<IActionResult> UpdatePreferences(
        [FromBody] NotificationPreferenceDto request,
        CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(
            new UpdateNotificationPreferencesCommand(
                request.EmailEnabled,
                request.SmsEnabled,
                request.InAppEnabled,
                request.Reminder24hEnabled,
                request.Reminder2hEnabled),
            cancellationToken).ConfigureAwait(false));

    /// <summary>Marks a notification as read.</summary>
    [HttpPost("{id:guid}/read")]
    [EnableRateLimiting("notifications")]
    public async Task<IActionResult> MarkRead(Guid id, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new MarkNotificationReadCommand(id), cancellationToken).ConfigureAwait(false));
}
