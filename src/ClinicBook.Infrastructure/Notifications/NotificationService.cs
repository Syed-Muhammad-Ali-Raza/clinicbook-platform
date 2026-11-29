using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Notifications;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ClinicBook.Infrastructure.Notifications;

/// <summary>
/// Dispatches notifications to enabled channels with preference-aware delivery.
/// </summary>
public sealed partial class NotificationService : INotificationService
{
    private readonly IRepository<NotificationPreference> _preferences;
    private readonly IRepository<Notification> _notifications;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEnumerable<INotificationChannel> _channels;
    private readonly IClock _clock;
    private readonly NotificationOptions _options;
    private readonly ILogger<NotificationService> _logger;

    /// <summary>Initializes the service.</summary>
    public NotificationService(
        IRepository<NotificationPreference> preferences,
        IRepository<Notification> notifications,
        IUnitOfWork unitOfWork,
        IEnumerable<INotificationChannel> channels,
        IClock clock,
        IOptions<NotificationOptions> options,
        ILogger<NotificationService> logger)
    {
        _preferences = preferences;
        _notifications = notifications;
        _unitOfWork = unitOfWork;
        _channels = channels;
        _clock = clock;
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task DispatchAsync(NotificationDispatch dispatch, CancellationToken cancellationToken = default)
    {
        var preference = await GetPreferenceAsync(dispatch.UserId, cancellationToken).ConfigureAwait(false);
        foreach (var channelType in Enum.GetValues<NotificationChannel>())
        {
            if (!ShouldSend(channelType, preference, dispatch))
            {
                continue;
            }

            var channel = _channels.FirstOrDefault(c => c.Channel == channelType);
            if (channel is null)
            {
                continue;
            }

            Notification? inAppRecord = null;
            if (channelType == NotificationChannel.InApp)
            {
                inAppRecord = Notification.Create(
                    dispatch.UserId,
                    channelType,
                    dispatch.Title,
                    dispatch.Message,
                    dispatch.RelatedEntityType,
                    dispatch.RelatedEntityId);
                await _notifications.AddAsync(inAppRecord, cancellationToken).ConfigureAwait(false);
            }

            try
            {
                await channel.SendAsync(dispatch with { Channel = channelType }, cancellationToken).ConfigureAwait(false);
                if (inAppRecord is not null)
                {
                    inAppRecord.MarkSent(NormalizeUtc(_clock.UtcNow));
                    await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                }
            }
            catch (Exception ex)
            {
                LogDeliveryFailed(_logger, ex, channelType);
                if (inAppRecord is not null)
                {
                    inAppRecord.MarkFailed();
                    await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                }
            }
        }
    }

    private async Task<NotificationPreference> GetPreferenceAsync(Guid userId, CancellationToken cancellationToken)
    {
        var existing = await _preferences.ListAsync(
            new NotificationSpecifications.PreferencesForUser(userId),
            cancellationToken).ConfigureAwait(false);
        return existing.Count > 0 ? existing[0] : NotificationPreference.Create(userId);
    }

    private bool ShouldSend(NotificationChannel channel, NotificationPreference preference, NotificationDispatch dispatch)
        => channel switch
        {
            NotificationChannel.Email => _options.EmailEnabled && preference.EmailEnabled && !string.IsNullOrWhiteSpace(dispatch.Email),
            NotificationChannel.Sms => _options.SmsEnabled && preference.SmsEnabled && !string.IsNullOrWhiteSpace(dispatch.PhoneNumber),
            NotificationChannel.InApp => _options.InAppEnabled && preference.InAppEnabled,
            _ => false
        };

    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Warning,
        Message = "Notification delivery failed on channel {Channel}.")]
    private static partial void LogDeliveryFailed(ILogger logger, Exception exception, NotificationChannel channel);

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
