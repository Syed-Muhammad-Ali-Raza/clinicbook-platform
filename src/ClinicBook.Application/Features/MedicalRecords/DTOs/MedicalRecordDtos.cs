namespace ClinicBook.Application.Features.MedicalRecords.DTOs;

/// <summary>Public representation of a decrypted medical note.</summary>
/// <param name="Id">Note identifier.</param>
/// <param name="AppointmentId">Appointment identifier.</param>
/// <param name="PatientId">Patient identifier.</param>
/// <param name="ProviderId">Provider identifier.</param>
/// <param name="ClinicId">Clinic identifier.</param>
/// <param name="Title">Note title.</param>
/// <param name="Content">Decrypted note content.</param>
/// <param name="CreatedAtUtc">Creation time in UTC.</param>
/// <param name="UpdatedAtUtc">Last update time in UTC, if any.</param>
public sealed record MedicalNoteDto(
    Guid Id,
    Guid AppointmentId,
    Guid PatientId,
    Guid ProviderId,
    Guid ClinicId,
    string Title,
    string Content,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc);

/// <summary>Public representation of an attachment.</summary>
/// <param name="Id">Attachment identifier.</param>
/// <param name="AppointmentId">Appointment identifier.</param>
/// <param name="PatientId">Patient identifier.</param>
/// <param name="ProviderId">Provider identifier.</param>
/// <param name="ClinicId">Clinic identifier.</param>
/// <param name="FileName">Decrypted original file name.</param>
/// <param name="ContentType">Validated MIME type.</param>
/// <param name="SizeBytes">Original file size in bytes.</param>
/// <param name="Sha256">Hex-encoded SHA-256 digest.</param>
/// <param name="ScanStatus">Malware scan status.</param>
/// <param name="CreatedAtUtc">Creation time in UTC.</param>
public sealed record AttachmentDto(
    Guid Id,
    Guid AppointmentId,
    Guid PatientId,
    Guid ProviderId,
    Guid ClinicId,
    string FileName,
    string ContentType,
    long SizeBytes,
    string Sha256,
    string ScanStatus,
    DateTime CreatedAtUtc);

/// <summary>Decrypted attachment bytes for an authorized download.</summary>
/// <param name="FileName">Decrypted original file name.</param>
/// <param name="ContentType">Validated MIME type.</param>
/// <param name="Content">Decrypted file bytes.</param>
#pragma warning disable CA1819 // File download payloads are intentionally byte arrays.
public sealed record AttachmentDownloadDto(string FileName, string ContentType, byte[] Content);
#pragma warning restore CA1819

/// <summary>Request body for creating a medical note.</summary>
/// <param name="Title">Note title.</param>
/// <param name="Content">Plaintext note content.</param>
public sealed record CreateMedicalNoteRequest(string Title, string Content);

/// <summary>Request body for updating a medical note.</summary>
/// <param name="Title">Replacement title.</param>
/// <param name="Content">Replacement plaintext content.</param>
public sealed record UpdateMedicalNoteRequest(string Title, string Content);
