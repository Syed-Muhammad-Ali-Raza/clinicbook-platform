using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Queries.GetAppointmentById;

/// <summary>Returns an appointment when the current user is authorized to see it.</summary>
public sealed class GetAppointmentByIdQueryHandler : IRequestHandler<GetAppointmentByIdQuery, Result<AppointmentDto>>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Patient> _patients;
    private readonly ICurrentUser _currentUser;

    /// <summary>Initializes the handler.</summary>
    public GetAppointmentByIdQueryHandler(
        IRepository<Appointment> appointments,
        IRepository<Patient> patients,
        ICurrentUser currentUser)
    {
        _appointments = appointments;
        _patients = patients;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<Result<AppointmentDto>> Handle(GetAppointmentByIdQuery request, CancellationToken cancellationToken)
    {
        var appointment = await _appointments.GetByIdAsync(request.AppointmentId, cancellationToken).ConfigureAwait(false);
        if (appointment is null)
        {
            return Result<AppointmentDto>.Failure(new Error("Appointment.NotFound", "Appointment was not found.", ErrorType.NotFound));
        }

        var patients = await _patients.ListAsync(
            new AppointmentSpecifications.PatientByUser(_currentUser.UserId ?? Guid.Empty),
            cancellationToken).ConfigureAwait(false);
        var guardError = AppointmentAccessGuard.Check(
            appointment,
            patients.Count > 0 ? patients[0].Id : Guid.Empty,
            _currentUser);
        if (guardError is not null)
        {
            return Result<AppointmentDto>.Failure(guardError);
        }

        return Result<AppointmentDto>.Success(AppointmentMapper.ToDto(appointment));
    }
}
