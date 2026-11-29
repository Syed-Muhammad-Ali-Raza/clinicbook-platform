using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.MedicalRecords.Queries.GetMedicalNote;

/// <summary>Gets a single decrypted medical note.</summary>
/// <param name="NoteId">Note identifier.</param>
public sealed record GetMedicalNoteQuery(Guid NoteId) : IRequest<Result<MedicalNoteDto>>;
