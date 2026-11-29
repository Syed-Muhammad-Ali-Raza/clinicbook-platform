namespace ClinicBook.Domain.Enums;

/// <summary>Channels that can deliver a notification.</summary>
public enum NotificationChannel
{
    /// <summary>Email delivery.</summary>
    Email = 0,

    /// <summary>SMS delivery.</summary>
    Sms = 1,

    /// <summary>In-app real-time delivery.</summary>
    InApp = 2
}

/// <summary>Lifecycle states of a notification.</summary>
public enum NotificationStatus
{
    /// <summary>Notification is pending delivery.</summary>
    Pending = 0,

    /// <summary>Notification was sent.</summary>
    Sent = 1,

    /// <summary>Notification delivery failed.</summary>
    Failed = 2
}

/// <summary>Lifecycle states of an outbox message.</summary>
public enum OutboxStatus
{
    /// <summary>Message is waiting to be processed.</summary>
    Pending = 0,

    /// <summary>Message was processed successfully.</summary>
    Processed = 1,

    /// <summary>Message processing failed.</summary>
    Failed = 2
}

/// <summary>Supported appointment reminder windows.</summary>
public enum ReminderKind
{
    /// <summary>Reminder sent approximately twenty-four hours before the appointment.</summary>
    TwentyFourHours = 0,

    /// <summary>Reminder sent approximately two hours before the appointment.</summary>
    TwoHours = 1
}

/// <summary>Lifecycle states of a reminder.</summary>
public enum ReminderStatus
{
    /// <summary>Reminder has been scheduled for delivery.</summary>
    Scheduled = 0,

    /// <summary>Reminder was sent.</summary>
    Sent = 1,

    /// <summary>Reminder delivery failed.</summary>
    Failed = 2
}
