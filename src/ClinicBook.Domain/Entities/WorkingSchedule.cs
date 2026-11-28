using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Represents a provider's weekly working schedule for a day of week.
/// </summary>
public sealed class WorkingSchedule : AuditableEntity
{
    /// <summary>Provider identifier.</summary>
    public Guid ProviderId { get; set; }

    /// <summary>Day of week (0=Sunday ... 6=Saturday).</summary>
    public DayOfWeek DayOfWeek { get; set; }

    /// <summary>Work start time in the clinic local time zone.</summary>
    public TimeOnly StartTime { get; set; }

    /// <summary>Work end time in the clinic local time zone.</summary>
    public TimeOnly EndTime { get; set; }

    /// <summary>Whether this schedule entry is active.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Provider navigation.</summary>
    public Provider? Provider { get; set; }

    /// <summary>Breaks within this schedule.</summary>
    public ICollection<ScheduleBreak> Breaks { get; set; } = new List<ScheduleBreak>();
}
