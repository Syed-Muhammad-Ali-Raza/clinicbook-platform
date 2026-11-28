using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Represents a clinic-wide holiday/closure date.
/// </summary>
public sealed class Holiday : AuditableEntity
{
    /// <summary>Clinic identifier.</summary>
    public Guid ClinicId { get; set; }

    /// <summary>Holiday date in the clinic's local calendar.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Holiday name/label.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Clinic navigation.</summary>
    public Clinic? Clinic { get; set; }
}
