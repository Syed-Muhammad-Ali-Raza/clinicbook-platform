using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Represents a medical specialty.
/// </summary>
public sealed class Specialty : AuditableEntity
{
    /// <summary>Specialty name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional description.</summary>
    public string? Description { get; set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Provider-specialty links.</summary>
    public ICollection<ProviderSpecialty> ProviderSpecialties { get; set; } = new List<ProviderSpecialty>();
}
