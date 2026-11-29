using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.MedicalRecords.Queries.ListAppointmentMedicalNotes;

/// <summary>Lists medical notes for an appointment.</summary>
/// <param name="AppointmentId">Appointment identifier.</param>
/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Page size, capped at 100.</param>
public sealed record ListAppointmentMedicalNotesQuery(Guid AppointmentId, int Page = 1, int PageSize = 20)
    : IRequest<Result<PagedResult<MedicalNoteDto>>>;
