using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Commands.ConfirmAppointment;

/// <summary>
/// Confirms a held or paid appointment. Payment is required for priced services.
/// </summary>
public sealed record ConfirmAppointmentCommand(Guid AppointmentId)
    : IRequest<Result<AppointmentDto>>, ITransactionalCommand;
