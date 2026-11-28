using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Represents a provider (doctor/practitioner) within a clinic.
/// </summary>
public sealed class Provider : AuditableEntity
{
    /// <summary>Clinic that owns this provider.</summary>
    public Guid ClinicId { get; set; }

    /// <summary>Optional linked user account identifier.</summary>
    public Guid? UserId { get; set; }

    /// <summary>Display name shown to patients.</summary>
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Professional bio or summary.</summary>
    public string? Bio { get; set; }

    /// <summary>Whether the provider is active.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Whether the provider is accepting new patients.</summary>
    public bool AcceptsNewPatients { get; set; } = true;

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; set; }

    /// <summary>Owning clinic navigation.</summary>
    public Clinic? Clinic { get; set; }

    /// <summary>Specialty links.</summary>
    public ICollection<ProviderSpecialty> ProviderSpecialties { get; set; } = new List<ProviderSpecialty>();

    /// <summary>Services offered by this provider.</summary>
    public ICollection<Service> Services { get; set; } = new List<Service>();

    /// <summary>Weekly working schedules.</summary>
    public ICollection<WorkingSchedule> WorkingSchedules { get; set; } = new List<WorkingSchedule>();

    /// <summary>Provider time-off entries.</summary>
    public ICollection<TimeOff> TimeOffs { get; set; } = new List<TimeOff>();
}
