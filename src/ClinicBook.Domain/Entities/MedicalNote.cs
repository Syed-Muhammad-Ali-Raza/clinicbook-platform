using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// An encrypted clinical note attached to an appointment. Content is never stored in plaintext.
/// </summary>
public sealed class MedicalNote : AuditableEntity
{
#pragma warning disable CA1819 // Encrypted payloads are intentionally exposed as byte arrays for EF Core mapping.
    /// <summary>Encrypted note content.</summary>
    public byte[] EncryptedContent { get; private set; } = [];
#pragma warning restore CA1819

    /// <summary>Appointment this note belongs to.</summary>
    public Guid AppointmentId { get; private set; }

    /// <summary>Patient the note concerns.</summary>
    public Guid PatientId { get; private set; }

    /// <summary>Provider who owns the note.</summary>
    public Guid ProviderId { get; private set; }

    /// <summary>Clinic that owns the record.</summary>
    public Guid ClinicId { get; private set; }

    /// <summary>Non-sensitive note title.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Creates a new encrypted medical note.</summary>
    /// <param name="appointmentId">Appointment identifier.</param>
    /// <param name="patientId">Patient identifier.</param>
    /// <param name="providerId">Provider identifier.</param>
    /// <param name="clinicId">Clinic identifier.</param>
    /// <param name="title">Note title.</param>
    /// <param name="encryptedContent">Already encrypted note content.</param>
    /// <param name="nowUtc">Current UTC time.</param>
    public static MedicalNote Create(
        Guid appointmentId,
        Guid patientId,
        Guid providerId,
        Guid clinicId,
        string title,
        byte[] encryptedContent,
        DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(encryptedContent);
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A note title is required.", nameof(title));
        }

        return new MedicalNote
        {
            AppointmentId = appointmentId,
            PatientId = patientId,
            ProviderId = providerId,
            ClinicId = clinicId,
            Title = title.Trim(),
            EncryptedContent = encryptedContent,
            CreatedAtUtc = NormalizeUtc(nowUtc)
        };
    }

    /// <summary>Updates the title and encrypted content of the note.</summary>
    /// <param name="title">Replacement title.</param>
    /// <param name="encryptedContent">Replacement encrypted content.</param>
    /// <param name="nowUtc">Current UTC time.</param>
    public void Update(string title, byte[] encryptedContent, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(encryptedContent);
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("A note title is required.", nameof(title));
        }

        if (IsDeleted)
        {
            throw new InvalidOperationException("An archived medical note cannot be updated.");
        }

        Title = title.Trim();
        EncryptedContent = encryptedContent;
        UpdatedAtUtc = NormalizeUtc(nowUtc);
    }

    /// <summary>Soft deletes the note.</summary>
    /// <param name="nowUtc">Current UTC time.</param>
    public void Archive(DateTime nowUtc)
    {
        if (IsDeleted)
        {
            return;
        }

        var now = NormalizeUtc(nowUtc);
        IsDeleted = true;
        DeletedAtUtc = now;
        UpdatedAtUtc = now;
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
