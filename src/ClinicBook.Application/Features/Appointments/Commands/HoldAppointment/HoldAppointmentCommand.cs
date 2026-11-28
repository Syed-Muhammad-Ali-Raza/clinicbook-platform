using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Commands.HoldAppointment;

/// <summary>
/// Temporarily holds an available slot for the authenticated patient.
/// </summary>
public sealed record HoldAppointmentCommand(
    Guid ProviderId,
    Guid ServiceId,
    DateTime StartUtc,
    string? IdempotencyKey = null)
    : IRequest<Result<AppointmentDto>>, ITransactionalCommand;
