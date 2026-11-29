using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.MedicalRecords.Commands.CreateMedicalNote;

/// <summary>Creates an encrypted clinical note for an appointment.</summary>
/// <param name="AppointmentId">Appointment identifier.</param>
/// <param name="Title">Non-sensitive note title.</param>
/// <param name="Content">Plaintext note content, encrypted before persistence.</param>
public sealed record CreateMedicalNoteCommand(Guid AppointmentId, string Title, string Content)
    : IRequest<Result<MedicalNoteDto>>, ITransactionalCommand;
