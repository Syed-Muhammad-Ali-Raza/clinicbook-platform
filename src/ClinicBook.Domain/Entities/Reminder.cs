using ClinicBook.Domain.Common;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Scheduled appointment reminder.
/// </summary>
public sealed class Reminder : AuditableEntity
{
    /// <summary>Appointment the reminder belongs to.</summary>
    public Guid AppointmentId { get; private set; }

    /// <summary>User receiving the reminder.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Reminder window kind.</summary>
    public ReminderKind Kind { get; private set; }

    /// <summary>UTC time the reminder is scheduled for.</summary>
    public DateTime ScheduledForUtc { get; private set; }

    /// <summary>UTC time the reminder was sent.</summary>
    public DateTime? SentAtUtc { get; private set; }

    /// <summary>Current reminder status.</summary>
    public ReminderStatus Status { get; private set; } = ReminderStatus.Scheduled;

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Schedules a reminder.</summary>
    public static Reminder Schedule(Guid appointmentId, Guid userId, ReminderKind kind, DateTime scheduledForUtc)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(appointmentId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);

        return new Reminder
        {
            AppointmentId = appointmentId,
            UserId = userId,
            Kind = kind,
            ScheduledForUtc = NormalizeUtc(scheduledForUtc),
            Status = ReminderStatus.Scheduled
        };
    }

    /// <summary>Marks the reminder as sent.</summary>
    public void MarkSent(DateTime nowUtc)
    {
        Status = ReminderStatus.Sent;
        SentAtUtc = NormalizeUtc(nowUtc);
    }

    /// <summary>Marks the reminder as failed.</summary>
    public void MarkFailed()
    {
        Status = ReminderStatus.Failed;
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
