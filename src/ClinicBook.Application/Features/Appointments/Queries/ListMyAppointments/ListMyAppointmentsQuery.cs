using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Queries.ListMyAppointments;

/// <summary>Lists appointments belonging to the authenticated patient.</summary>
public sealed record ListMyAppointmentsQuery : PagedQuery, IRequest<Result<PagedResult<AppointmentDto>>>;
