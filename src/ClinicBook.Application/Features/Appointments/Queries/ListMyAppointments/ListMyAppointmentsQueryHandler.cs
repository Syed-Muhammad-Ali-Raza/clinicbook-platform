using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Queries.ListMyAppointments;

/// <summary>Returns a paged list of the current patient's appointments.</summary>
public sealed class ListMyAppointmentsQueryHandler : IRequestHandler<ListMyAppointmentsQuery, Result<PagedResult<AppointmentDto>>>
{
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<Appointment> _appointments;
    private readonly ICurrentUser _currentUser;

    /// <summary>Initializes the handler.</summary>
    public ListMyAppointmentsQueryHandler(
        IRepository<Patient> patients,
        IRepository<Appointment> appointments,
        ICurrentUser currentUser)
    {
        _patients = patients;
        _appointments = appointments;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AppointmentDto>>> Handle(ListMyAppointmentsQuery request, CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
        {
            return Result<PagedResult<AppointmentDto>>.Failure(
                new Error("Appointment.Unauthenticated", "Authentication is required.", ErrorType.Unauthorized));
        }

        var patients = await _patients.ListAsync(
            new AppointmentSpecifications.PatientByUser(_currentUser.UserId.Value),
            cancellationToken).ConfigureAwait(false);
        if (patients.Count == 0)
        {
            return Result<PagedResult<AppointmentDto>>.Success(
                new PagedResult<AppointmentDto>([], 0, request.Page, request.PageSize));
        }

        var spec = new PagedAppointmentsByPatient(patients[0].Id, request.Skip, request.PageSize);
        var items = await _appointments.ListAsync(spec, cancellationToken).ConfigureAwait(false);
        var total = await _appointments.CountAsync(
            new AppointmentSpecifications.ByPatient(patients[0].Id),
            cancellationToken).ConfigureAwait(false);

        return Result<PagedResult<AppointmentDto>>.Success(
            new PagedResult<AppointmentDto>(
                items.Select(AppointmentMapper.ToDto).ToList(),
                total,
                request.Page,
                request.PageSize));
    }

    private sealed class PagedAppointmentsByPatient : Specification<Appointment>
    {
        public PagedAppointmentsByPatient(Guid patientId, int skip, int take)
        {
            Criteria = a => a.PatientId == patientId && !a.IsDeleted;
            AddInclude("Service");
            AddInclude("Provider");
            ApplyOrderByDescending(a => a.StartUtc);
            ApplyPaging(skip, take);
        }
    }
}
