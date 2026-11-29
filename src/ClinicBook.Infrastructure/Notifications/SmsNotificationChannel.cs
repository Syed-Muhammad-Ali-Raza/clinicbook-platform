using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Infrastructure.Notifications;

/// <summary>
/// Sends notification dispatches by SMS.
/// </summary>
public sealed class SmsNotificationChannel : INotificationChannel
{
    private readonly ISmsSender _smsSender;

    /// <summary>Initializes the channel.</summary>
    public SmsNotificationChannel(ISmsSender smsSender)
    {
        _smsSender = smsSender;
    }

    /// <inheritdoc />
    public NotificationChannel Channel => NotificationChannel.Sms;

    /// <inheritdoc />
    public async Task SendAsync(NotificationDispatch dispatch, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dispatch.PhoneNumber))
        {
            return;
        }

        await _smsSender.SendSmsAsync(dispatch.PhoneNumber, dispatch.Message, cancellationToken).ConfigureAwait(false);
    }
}
