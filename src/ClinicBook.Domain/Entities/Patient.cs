using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Patient profile linked to an identity user.
/// </summary>
public sealed class Patient : AuditableEntity
{
    /// <summary>Identity user that owns this patient profile.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Optional clinic that registered the patient.</summary>
    public Guid? ClinicId { get; private set; }

    /// <summary>Display name, populated when the patient completes their profile.</summary>
    public string DisplayName { get; private set; } = string.Empty;

    /// <summary>Contact email, populated when the patient completes their profile.</summary>
    public string? Email { get; private set; }

    /// <summary>Optional contact phone number.</summary>
    public string? Phone { get; private set; }

    /// <summary>Whether the patient consented to data processing.</summary>
    public bool HasConsented { get; private set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Clinic navigation.</summary>
    public Clinic? Clinic { get; private set; }

    /// <summary>Creates a patient profile for the given identity user.</summary>
    public static Patient Create(Guid userId, Guid? clinicId = null)
        => new()
        {
            UserId = userId,
            ClinicId = clinicId
        };

    /// <summary>Updates the patient's contact profile.</summary>
    public void UpdateProfile(string displayName, string? email, string? phone, bool hasConsented)
    {
        DisplayName = displayName?.Trim() ?? string.Empty;
        Email = email?.Trim();
        Phone = phone?.Trim();
        HasConsented = hasConsented;
    }
}
