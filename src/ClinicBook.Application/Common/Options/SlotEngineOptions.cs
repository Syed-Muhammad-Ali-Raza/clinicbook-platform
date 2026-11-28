namespace ClinicBook.Application.Common.Options;

/// <summary>
/// Configuration for slot generation, booking policies, and availability caching.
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

    /// <summary>Number of minutes a temporary hold protects a slot.</summary>
    public int HoldMinutes { get; set; } = 10;

    /// <summary>Minimum notice required to cancel without an administrative override.</summary>
    public int CancellationWindowMinutes { get; set; } = 120;

    /// <summary>Maximum number of reschedules allowed per booking chain.</summary>
    public int MaxReschedules { get; set; } = 2;

    /// <summary>Notice, in minutes, above which a cancellation receives a full refund.</summary>
    public int FullRefundNoticeMinutes { get; set; } = 1440;

    /// <summary>Notice, in minutes, below which a cancellation receives no refund.</summary>
    public int NoRefundNoticeMinutes { get; set; } = 120;
}
