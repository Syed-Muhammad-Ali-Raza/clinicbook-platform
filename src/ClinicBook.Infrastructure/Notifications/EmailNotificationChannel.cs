using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Infrastructure.Notifications;

/// <summary>
/// Sends notification dispatches by email.
/// </summary>
public sealed class EmailNotificationChannel : INotificationChannel
{
    private readonly IEmailSender _emailSender;

    /// <summary>Initializes the channel.</summary>
    public EmailNotificationChannel(IEmailSender emailSender)
    {
        _emailSender = emailSender;
    }

    /// <inheritdoc />
    public NotificationChannel Channel => NotificationChannel.Email;

    /// <inheritdoc />
    public async Task SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dispatch.Email))
        {
            return;
        }

        await _emailSender.SendEmailAsync(dispatch.Email, dispatch.Title, dispatch.Message, cancellationToken).ConfigureAwait(false);
    }
}
