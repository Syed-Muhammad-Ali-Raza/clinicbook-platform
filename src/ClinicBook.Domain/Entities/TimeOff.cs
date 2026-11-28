using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Represents provider time off / unavailability.
/// </summary>
public sealed class TimeOff : AuditableEntity
{
    /// <summary>Provider identifier.</summary>
    public Guid ProviderId { get; set; }

    /// <summary>Start of time off in UTC.</summary>
    public DateTime StartUtc { get; set; }

    /// <summary>End of time off in UTC.</summary>
    public DateTime EndUtc { get; set; }

    /// <summary>Optional reason.</summary>
    public string? Reason { get; set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Provider navigation.</summary>
    public Provider? Provider { get; set; }
}
