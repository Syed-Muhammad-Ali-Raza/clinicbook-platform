using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.MedicalRecords.Commands.ArchiveMedicalNote;

/// <summary>Soft deletes a medical note.</summary>
/// <param name="NoteId">Note identifier.</param>
public sealed record ArchiveMedicalNoteCommand(Guid NoteId) : IRequest<Result>, ITransactionalCommand;
