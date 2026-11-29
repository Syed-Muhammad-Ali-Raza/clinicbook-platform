using ClinicBook.Domain.Common;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// An encrypted, access-controlled file linked to an appointment.
/// </summary>
public sealed class Attachment : AuditableEntity
{
#pragma warning disable CA1819 // Encrypted file names are intentionally exposed as byte arrays for EF Core mapping.
    /// <summary>Encrypted original file name.</summary>
    public byte[] EncryptedFileName { get; private set; } = [];
#pragma warning restore CA1819

    /// <summary>Appointment this attachment belongs to.</summary>
    public Guid AppointmentId { get; private set; }

    /// <summary>Patient the attachment concerns.</summary>
    public Guid PatientId { get; private set; }

    /// <summary>Provider who owns the attachment.</summary>
    public Guid ProviderId { get; private set; }

    /// <summary>Clinic that owns the record.</summary>
    public Guid ClinicId { get; private set; }

    /// <summary>Declared MIME type, validated against the extension and file signature.</summary>
    public string ContentType { get; private set; } = string.Empty;

    /// <summary>Length of the original file in bytes.</summary>
    public long SizeBytes { get; private set; }

    /// <summary>Hex-encoded SHA-256 digest of the original file.</summary>
    public string Sha256 { get; private set; } = string.Empty;

    /// <summary>Opaque storage provider key. It contains no path or file name.</summary>
    public string StorageKey { get; private set; } = string.Empty;

    /// <summary>Malware scan outcome.</summary>
    public AttachmentScanStatus ScanStatus { get; private set; } = AttachmentScanStatus.Pending;

    /// <summary>Client idempotency key, if one was supplied.</summary>
    public string? IdempotencyKey { get; private set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Creates an attachment whose file name and content have already been encrypted.</summary>
    /// <param name="appointmentId">Appointment identifier.</param>
    /// <param name="patientId">Patient identifier.</param>
    /// <param name="providerId">Provider identifier.</param>
    /// <param name="clinicId">Clinic identifier.</param>
    /// <param name="encryptedFileName">Encrypted original file name.</param>
    /// <param name="contentType">Validated MIME type.</param>
    /// <param name="sizeBytes">Original file size in bytes.</param>
    /// <param name="sha256">Hex-encoded SHA-256 digest of the original file.</param>
    /// <param name="storageKey">Opaque storage key.</param>
    /// <param name="nowUtc">Current UTC time.</param>
    /// <param name="idempotencyKey">Optional idempotency key.</param>
    public static Attachment Create(
        Guid appointmentId,
        Guid patientId,
        Guid providerId,
        Guid clinicId,
        byte[] encryptedFileName,
        string contentType,
        long sizeBytes,
        string sha256,
        string storageKey,
        DateTime nowUtc,
        string? idempotencyKey = null)
    {
        ArgumentNullException.ThrowIfNull(encryptedFileName);
        if (string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException("A content type is required.", nameof(contentType));
        }

        if (string.IsNullOrWhiteSpace(storageKey))
        {
            throw new ArgumentException("A storage key is required.", nameof(storageKey));
        }

        if (sizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeBytes), "File size must be positive.");
        }

        return new Attachment
        {
            AppointmentId = appointmentId,
            PatientId = patientId,
            ProviderId = providerId,
            ClinicId = clinicId,
            EncryptedFileName = encryptedFileName,
            ContentType = contentType.Trim(),
            SizeBytes = sizeBytes,
            Sha256 = sha256,
            StorageKey = storageKey,
            ScanStatus = AttachmentScanStatus.Pending,
            IdempotencyKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey.Trim(),
            CreatedAtUtc = NormalizeUtc(nowUtc)
        };
    }

    /// <summary>Marks the attachment as having passed the malware scan.</summary>
    public void MarkScanClean() => ScanStatus = AttachmentScanStatus.Clean;

    /// <summary>Marks the attachment as having failed the malware scan.</summary>
    public void MarkScanInfected() => ScanStatus = AttachmentScanStatus.Infected;

    /// <summary>Soft deletes the attachment.</summary>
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
