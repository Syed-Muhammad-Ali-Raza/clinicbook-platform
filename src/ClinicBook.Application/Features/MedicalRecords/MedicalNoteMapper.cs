using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Entities;

namespace ClinicBook.Application.Features.MedicalRecords;

/// <summary>Pure mapper from medical note entities to API DTOs.</summary>
public static class MedicalNoteMapper
{
    /// <summary>Maps a note using content already decrypted by the caller.</summary>
    /// <param name="note">Medical note entity.</param>
    /// <param name="decryptedContent">Decrypted note content.</param>
    /// <returns>Public note representation.</returns>
    public static MedicalNoteDto ToDto(MedicalNote note, string decryptedContent)
        => new(
            note.Id,
            note.AppointmentId,
            note.PatientId,
            note.ProviderId,
            note.ClinicId,
            note.Title,
            decryptedContent,
            note.CreatedAtUtc,
            note.UpdatedAtUtc);
}
