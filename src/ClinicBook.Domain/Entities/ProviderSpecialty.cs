using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Join entity linking providers to specialties.
/// </summary>
public sealed class ProviderSpecialty : AuditableEntity
{
    /// <summary>Provider identifier.</summary>
    public Guid ProviderId { get; set; }

    /// <summary>Specialty identifier.</summary>
    public Guid SpecialtyId { get; set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Provider navigation.</summary>
    public Provider? Provider { get; set; }

    /// <summary>Specialty navigation.</summary>
    public Specialty? Specialty { get; set; }
}
