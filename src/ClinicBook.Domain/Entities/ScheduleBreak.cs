using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Represents a break within a working schedule.
/// </summary>
public sealed class ScheduleBreak : AuditableEntity
{
    /// <summary>Parent working schedule identifier.</summary>
    public Guid WorkingScheduleId { get; set; }

    /// <summary>Break start time in clinic local time.</summary>
    public TimeOnly StartTime { get; set; }

    /// <summary>Break end time in clinic local time.</summary>
    public TimeOnly EndTime { get; set; }

    /// <summary>Optional label (e.g. Lunch).</summary>
    public string? Label { get; set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Parent schedule navigation.</summary>
    public WorkingSchedule? WorkingSchedule { get; set; }
}
