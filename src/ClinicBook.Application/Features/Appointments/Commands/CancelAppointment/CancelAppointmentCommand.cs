using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Commands.CancelAppointment;

/// <summary>
/// Cancels an appointment and applies the configured refund policy.
/// </summary>
public sealed record CancelAppointmentCommand(Guid AppointmentId, string Reason)
    : IRequest<Result<AppointmentDto>>, ITransactionalCommand;
