namespace ClinicBook.Application.Common.Options;

/// <summary>
/// Retention settings for scheduled cleanup jobs.
/// </summary>
public sealed class CleanupOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Cleanup";

    /// <summary>Days to retain audit log entries.</summary>
    public int AuditLogRetentionDays { get; set; } = 90;

    /// <summary>Days to retain user-facing notifications.</summary>
    public int NotificationRetentionDays { get; set; } = 30;

    /// <summary>Days to retain processed outbox messages.</summary>
    public int OutboxRetentionDays { get; set; } = 7;
}
