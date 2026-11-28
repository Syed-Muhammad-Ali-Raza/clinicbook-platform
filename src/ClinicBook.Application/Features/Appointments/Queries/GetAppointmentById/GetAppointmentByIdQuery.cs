using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Queries.GetAppointmentById;

/// <summary>Gets a single appointment by id.</summary>
public sealed record GetAppointmentByIdQuery(Guid AppointmentId) : IRequest<Result<AppointmentDto>>;
