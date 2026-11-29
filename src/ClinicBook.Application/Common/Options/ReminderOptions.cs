namespace ClinicBook.Application.Common.Options;

/// <summary>
/// Configuration for appointment reminders and no-show processing.
/// </summary>
public sealed class ReminderOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Reminders";

    /// <summary>Whether reminder delivery is enabled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Minutes of tolerance when matching reminder windows.</summary>
    public int WindowToleranceMinutes { get; set; } = 5;

    /// <summary>Minutes after appointment end before it is marked as no-show.</summary>
    public int NoShowGraceMinutes { get; set; } = 15;
}
