namespace ClinicBook.Application.Common.Options;

/// <summary>
/// Configuration for slot generation and availability caching.
/// </summary>
public sealed class SlotEngineOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Booking";

    /// <summary>Buffer after each slot in minutes.</summary>
    public int BufferMinutes { get; set; }

    /// <summary>Minimum notice before a slot may be booked.</summary>
    public int MinimumNoticeMinutes { get; set; } = 60;

    /// <summary>Maximum number of days a slot may be booked in advance.</summary>
    public int MaximumAdvanceDays { get; set; } = 60;
}
