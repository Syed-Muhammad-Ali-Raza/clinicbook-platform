using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Represents a clinic/organization that hosts providers and services.
/// </summary>
public sealed class Clinic : AuditableEntity
{
    /// <summary>Clinic display name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Clinic address.</summary>
    public string? Address { get; set; }

    /// <summary>Contact phone number.</summary>
    public string? Phone { get; set; }

    /// <summary>Contact email address.</summary>
    public string? Email { get; set; }

    /// <summary>IANA time zone identifier for the clinic (e.g. "America/New_York").</summary>
    public string TimeZone { get; set; } = "UTC";

    /// <summary>Whether the clinic is active.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Providers belonging to this clinic.</summary>
    public ICollection<Provider> Providers { get; set; } = new List<Provider>();

    /// <summary>Services offered by this clinic.</summary>
    public ICollection<Service> Services { get; set; } = new List<Service>();

    /// <summary>Clinic-wide holidays.</summary>
    public ICollection<Holiday> Holidays { get; set; } = new List<Holiday>();
}
