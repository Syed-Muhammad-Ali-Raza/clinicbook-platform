using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Entities;

namespace ClinicBook.Application.Features.MedicalRecords;

/// <summary>Pure mapper from attachment entities to API DTOs.</summary>
public static class AttachmentMapper
{
    /// <summary>Maps an attachment using a file name already decrypted by the caller.</summary>
    /// <param name="attachment">Attachment entity.</param>
    /// <param name="decryptedFileName">Decrypted original file name.</param>
    /// <returns>Public attachment representation.</returns>
    public static AttachmentDto ToDto(Attachment attachment, string decryptedFileName)
        => new(
            attachment.Id,
            attachment.AppointmentId,
            attachment.PatientId,
            attachment.ProviderId,
            attachment.ClinicId,
            decryptedFileName,
            attachment.ContentType,
            attachment.SizeBytes,
            attachment.Sha256,
            attachment.ScanStatus.ToString(),
            attachment.CreatedAtUtc);

    /// <summary>Maps a decrypted download payload.</summary>
    /// <param name="attachment">Attachment entity.</param>
    /// <param name="decryptedFileName">Decrypted original file name.</param>
    /// <param name="content">Decrypted file bytes.</param>
    /// <returns>Download representation.</returns>
    public static AttachmentDownloadDto ToDownloadDto(Attachment attachment, string decryptedFileName, byte[] content)
        => new(decryptedFileName, attachment.ContentType, content);
}
