using ClinicBook.Domain.Common;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Temporary reservation of a provider slot while a patient completes booking.
/// </summary>
public sealed class SlotHold : AuditableEntity
{
    /// <summary>Appointment created with this hold.</summary>
    public Guid AppointmentId { get; private set; }

    /// <summary>Provider whose slot is held.</summary>
    public Guid ProviderId { get; private set; }

    /// <summary>UTC start of the held slot.</summary>
    public DateTime StartUtc { get; private set; }

    /// <summary>UTC end of the held slot.</summary>
    public DateTime EndUtc { get; private set; }

    /// <summary>UTC time after which the hold is no longer valid.</summary>
    public DateTime ExpiresAtUtc { get; private set; }

    /// <summary>Current state of the hold.</summary>
    public SlotHoldStatus Status { get; private set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Appointment navigation.</summary>
    public Appointment? Appointment { get; private set; }

    /// <summary>Provider navigation.</summary>
    public Provider? Provider { get; private set; }

    /// <summary>Creates an active slot hold.</summary>
    public static SlotHold Create(Guid appointmentId, Guid providerId, DateTime startUtc, DateTime endUtc, DateTime expiresAtUtc)
        => new()
        {
            AppointmentId = appointmentId,
            ProviderId = providerId,
            StartUtc = NormalizeUtc(startUtc),
            EndUtc = NormalizeUtc(endUtc),
            ExpiresAtUtc = NormalizeUtc(expiresAtUtc),
            Status = SlotHoldStatus.Active
        };

    /// <summary>Indicates whether the hold still protects the slot at the given time.</summary>
    public bool IsActiveAt(DateTime nowUtc)
        => Status == SlotHoldStatus.Active && ExpiresAtUtc > NormalizeUtc(nowUtc);

    /// <summary>Releases an active hold.</summary>
    public void Release()
    {
        EnsureActive();
        Status = SlotHoldStatus.Released;
    }

    /// <summary>Expires an active hold.</summary>
    public void Expire()
    {
        EnsureActive();
        Status = SlotHoldStatus.Expired;
    }

    private void EnsureActive()
    {
        if (Status != SlotHoldStatus.Active)
        {
            throw new InvalidOperationException($"Cannot change slot hold status from {Status}.");
        }
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
