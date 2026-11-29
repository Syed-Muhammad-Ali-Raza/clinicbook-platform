namespace ClinicBook.Application.Common.Options;

/// <summary>
/// Configuration for notification delivery.
/// </summary>
public sealed class NotificationOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Notifications";

    /// <summary>Whether email delivery is enabled.</summary>
    public bool EmailEnabled { get; set; } = true;

    /// <summary>Whether SMS delivery is enabled.</summary>
    public bool SmsEnabled { get; set; }

    /// <summary>Whether in-app delivery is enabled.</summary>
    public bool InAppEnabled { get; set; } = true;

    /// <summary>Maximum number of outbox messages processed per batch.</summary>
    public int OutboxBatchSize { get; set; } = 100;
}
