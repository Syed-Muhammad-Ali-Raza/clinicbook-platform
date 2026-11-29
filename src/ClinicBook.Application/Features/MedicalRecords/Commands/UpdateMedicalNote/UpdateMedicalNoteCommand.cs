using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.MedicalRecords.Commands.UpdateMedicalNote;

/// <summary>Updates an encrypted clinical note.</summary>
/// <param name="NoteId">Note identifier.</param>
/// <param name="Title">Replacement title.</param>
/// <param name="Content">Replacement plaintext content.</param>
public sealed record UpdateMedicalNoteCommand(Guid NoteId, string Title, string Content)
    : IRequest<Result<MedicalNoteDto>>, ITransactionalCommand;
