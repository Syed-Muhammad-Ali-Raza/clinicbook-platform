using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Commands.RescheduleAppointment;

/// <summary>
/// Moves an unpaid appointment to a different available slot.
/// </summary>
public sealed record RescheduleAppointmentCommand(Guid AppointmentId, DateTime StartUtc)
    : IRequest<Result<AppointmentDto>>, ITransactionalCommand;
