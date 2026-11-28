using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Represents a bookable service offered by a clinic/provider.
/// </summary>
public sealed class Service : AuditableEntity
{
    /// <summary>Clinic that owns this service.</summary>
    public Guid ClinicId { get; set; }

    /// <summary>Optional provider that offers this service.</summary>
    public Guid? ProviderId { get; set; }

    /// <summary>Service name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional description.</summary>
    public string? Description { get; set; }

    /// <summary>Duration in minutes.</summary>
    public int DurationMinutes { get; set; }

    /// <summary>Price in minor currency units (e.g. cents).</summary>
    public long PriceMinor { get; set; }

    /// <summary>ISO 4217 currency code.</summary>
    public string CurrencyCode { get; set; } = "USD";

    /// <summary>Whether the service is active.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Clinic navigation.</summary>
    public Clinic? Clinic { get; set; }

    /// <summary>Provider navigation.</summary>
    public Provider? Provider { get; set; }
}
