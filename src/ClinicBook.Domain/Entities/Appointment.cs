using ClinicBook.Domain.Common;
using ClinicBook.Domain.Enums;
using ClinicBook.Domain.Events;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Appointment aggregate. All status changes go through the state-machine methods.
/// </summary>
public sealed class Appointment : AuditableEntity
{
    private static readonly Dictionary<AppointmentStatus, AppointmentStatus[]> AllowedTransitions = new()
    {
        [AppointmentStatus.Held] = [AppointmentStatus.PendingPayment, AppointmentStatus.Cancelled, AppointmentStatus.Expired],
        [AppointmentStatus.PendingPayment] = [AppointmentStatus.Confirmed, AppointmentStatus.Cancelled, AppointmentStatus.Expired],
        [AppointmentStatus.Confirmed] = [AppointmentStatus.Completed, AppointmentStatus.Cancelled, AppointmentStatus.NoShow],
        [AppointmentStatus.Completed] = [],
        [AppointmentStatus.Cancelled] = [],
        [AppointmentStatus.NoShow] = [],
        [AppointmentStatus.Expired] = []
    };

    /// <summary>Clinic that owns the appointment.</summary>
    public Guid ClinicId { get; private set; }

    /// <summary>Provider delivering the appointment.</summary>
    public Guid ProviderId { get; private set; }

    /// <summary>Service booked for the appointment.</summary>
    public Guid ServiceId { get; private set; }

    /// <summary>Patient that owns the appointment.</summary>
    public Guid PatientId { get; private set; }

    /// <summary>UTC start of the appointment.</summary>
    public DateTime StartUtc { get; private set; }

    /// <summary>UTC end of the appointment.</summary>
    public DateTime EndUtc { get; private set; }

    /// <summary>Current state of the appointment.</summary>
    public AppointmentStatus Status { get; private set; }

    /// <summary>Price captured at booking time, in minor currency units.</summary>
    public long PriceMinor { get; private set; }

    /// <summary>ISO 4217 currency code captured at booking time.</summary>
    public string CurrencyCode { get; private set; } = "USD";

    /// <summary>UTC time the hold was created.</summary>
    public DateTime? HoldAtUtc { get; private set; }

    /// <summary>UTC time the appointment was confirmed.</summary>
    public DateTime? ConfirmedAtUtc { get; private set; }

    /// <summary>UTC time the appointment was cancelled.</summary>
    public DateTime? CancelledAtUtc { get; private set; }

    /// <summary>Reason recorded for a cancellation.</summary>
    public string? CancellationReason { get; private set; }

    /// <summary>Number of times this appointment has been rescheduled.</summary>
    public int RescheduleCount { get; private set; }

    /// <summary>Appointment that this appointment replaced, if rescheduled.</summary>
    public Guid? PreviousAppointmentId { get; private set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Clinic navigation.</summary>
    public Clinic? Clinic { get; private set; }

    /// <summary>Provider navigation.</summary>
    public Provider? Provider { get; private set; }

    /// <summary>Service navigation.</summary>
    public Service? Service { get; private set; }

    /// <summary>Patient navigation.</summary>
    public Patient? Patient { get; private set; }

    /// <summary>Creates an appointment in the Held state.</summary>
    public static Appointment Hold(
        Guid clinicId,
        Guid providerId,
        Guid serviceId,
        Guid patientId,
        DateTime startUtc,
        DateTime endUtc,
        long priceMinor,
        string currencyCode,
        DateTime nowUtc,
        int rescheduleCount = 0,
        Guid? previousAppointmentId = null)
    {
        var start = NormalizeUtc(startUtc);
        var end = NormalizeUtc(endUtc);
        if (end <= start)
        {
            throw new ArgumentException("Appointment end must be after its start.", nameof(endUtc));
        }

        var appointment = new Appointment
        {
            ClinicId = clinicId,
            ProviderId = providerId,
            ServiceId = serviceId,
            PatientId = patientId,
            StartUtc = start,
            EndUtc = end,
            PriceMinor = priceMinor,
            CurrencyCode = currencyCode,
            Status = AppointmentStatus.Held,
            HoldAtUtc = NormalizeUtc(nowUtc),
            RescheduleCount = rescheduleCount,
            PreviousAppointmentId = previousAppointmentId
        };
        appointment.RaiseDomainEvent(new AppointmentHeldEvent(appointment.Id, providerId, start, appointment.HoldAtUtc.Value));
        return appointment;
    }

    /// <summary>Moves a held appointment to PendingPayment.</summary>
    public void MarkPendingPayment()
    {
        EnsureTransition(AppointmentStatus.PendingPayment);
        Status = AppointmentStatus.PendingPayment;
    }

    /// <summary>Confirms a paid or free appointment.</summary>
    public void Confirm(DateTime nowUtc)
    {
        EnsureTransition(AppointmentStatus.Confirmed);
        Status = AppointmentStatus.Confirmed;
        ConfirmedAtUtc = NormalizeUtc(nowUtc);
        RaiseDomainEvent(new AppointmentConfirmedEvent(Id, PatientId, StartUtc, ConfirmedAtUtc.Value));
    }

    /// <summary>Marks a confirmed appointment as completed.</summary>
    public void Complete()
    {
        EnsureTransition(AppointmentStatus.Completed);
        Status = AppointmentStatus.Completed;
    }

    /// <summary>Cancels the appointment with a recorded reason.</summary>
    public void Cancel(string reason, DateTime nowUtc)
    {
        EnsureTransition(AppointmentStatus.Cancelled);
        Status = AppointmentStatus.Cancelled;
        CancelledAtUtc = NormalizeUtc(nowUtc);
        CancellationReason = string.IsNullOrWhiteSpace(reason) ? "Cancelled" : reason.Trim();
        RaiseDomainEvent(new AppointmentCancelledEvent(Id, CancellationReason, CancelledAtUtc.Value));
    }

    /// <summary>Marks a confirmed appointment as a no-show.</summary>
    public void MarkNoShow()
    {
        EnsureTransition(AppointmentStatus.NoShow);
        Status = AppointmentStatus.NoShow;
    }

    /// <summary>Expires a hold or an unpaid appointment.</summary>
    public void Expire(DateTime nowUtc)
    {
        EnsureTransition(AppointmentStatus.Expired);
        Status = AppointmentStatus.Expired;
        RaiseDomainEvent(new AppointmentExpiredEvent(Id, ProviderId, NormalizeUtc(nowUtc)));
    }

    /// <summary>Raised when this appointment is replaced by a rescheduled appointment.</summary>
    public void RecordRescheduled(Guid newAppointmentId, DateTime nowUtc)
        => RaiseDomainEvent(new AppointmentRescheduledEvent(Id, newAppointmentId, NormalizeUtc(nowUtc)));

    private void EnsureTransition(AppointmentStatus target)
    {
        if (!AllowedTransitions[Status].Contains(target))
        {
            throw new InvalidOperationException($"Cannot change appointment status from {Status} to {target}.");
        }
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
