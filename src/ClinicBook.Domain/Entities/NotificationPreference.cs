using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// User notification channel and reminder preferences.
/// </summary>
public sealed class NotificationPreference : AuditableEntity
{
    /// <summary>User that owns the preferences.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Whether email notifications are enabled.</summary>
    public bool EmailEnabled { get; private set; } = true;

    /// <summary>Whether SMS notifications are enabled.</summary>
    public bool SmsEnabled { get; private set; }

    /// <summary>Whether in-app notifications are enabled.</summary>
    public bool InAppEnabled { get; private set; } = true;

    /// <summary>Whether twenty-four-hour reminders are enabled.</summary>
    public bool Reminder24hEnabled { get; private set; } = true;

    /// <summary>Whether two-hour reminders are enabled.</summary>
    public bool Reminder2hEnabled { get; private set; } = true;

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Creates default notification preferences for a user.</summary>
    public static NotificationPreference Create(Guid userId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);

        return new NotificationPreference
        {
            UserId = userId
        };
    }

    /// <summary>Updates notification preferences.</summary>
    public void Update(
        bool emailEnabled,
        bool smsEnabled,
        bool inAppEnabled,
        bool reminder24hEnabled,
        bool reminder2hEnabled)
    {
        EmailEnabled = emailEnabled;
        SmsEnabled = smsEnabled;
        InAppEnabled = inAppEnabled;
        Reminder24hEnabled = reminder24hEnabled;
        Reminder2hEnabled = reminder2hEnabled;
    }
}
