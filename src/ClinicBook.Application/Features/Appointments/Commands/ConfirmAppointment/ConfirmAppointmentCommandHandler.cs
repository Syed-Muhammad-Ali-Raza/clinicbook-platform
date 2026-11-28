using ClinicBook.Application.Common.Exceptions;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Application.Features.Payments;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using MediatR;

namespace ClinicBook.Application.Features.Appointments.Commands.ConfirmAppointment;

/// <summary>
/// Confirms an appointment once payment requirements are satisfied.
/// </summary>
public sealed class ConfirmAppointmentCommandHandler : IRequestHandler<ConfirmAppointmentCommand, Result<AppointmentDto>>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<SlotHold> _holds;
    private readonly IRepository<Payment> _payments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly ISlotCacheInvalidator _cacheInvalidator;

    /// <summary>Initializes the handler.</summary>
    public ConfirmAppointmentCommandHandler(
        IRepository<Appointment> appointments,
        IRepository<Patient> patients,
        IRepository<SlotHold> holds,
        IRepository<Payment> payments,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        ISlotCacheInvalidator cacheInvalidator)
    {
        _appointments = appointments;
        _patients = patients;
        _holds = holds;
        _payments = payments;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _cacheInvalidator = cacheInvalidator;
    }

    /// <inheritdoc />
    public async Task<Result<AppointmentDto>> Handle(ConfirmAppointmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _appointments.GetByIdAsync(request.AppointmentId, cancellationToken).ConfigureAwait(false);
        if (appointment is null)
        {
            return Failure("Appointment.NotFound", "Appointment was not found.", ErrorType.NotFound);
        }

        var guardError = await CheckAccessAsync(appointment, cancellationToken).ConfigureAwait(false);
        if (guardError is not null)
        {
            return Result<AppointmentDto>.Failure(guardError);
        }

        if (appointment.Status == AppointmentStatus.Confirmed)
        {
            return Result<AppointmentDto>.Success(AppointmentMapper.ToDto(appointment));
        }

        if (appointment.Status is not (AppointmentStatus.Held or AppointmentStatus.PendingPayment))
        {
            return Failure("Appointment.InvalidState", "The appointment can no longer be confirmed.", ErrorType.Conflict);
        }

        if (appointment.PriceMinor > 0)
        {
            var payments = await _payments.ListAsync(
                new PaymentSpecifications.ByAppointment(appointment.Id),
                cancellationToken).ConfigureAwait(false);
            if (!payments.Any(p => p.Status is PaymentStatus.Succeeded or PaymentStatus.PartiallyRefunded))
            {
                return Failure("Payment.Required", "Payment must be completed before confirmation.", ErrorType.Conflict);
            }
        }

        var nowUtc = NormalizeUtc(_clock.UtcNow);
        try
        {
            if (appointment.Status == AppointmentStatus.Held)
            {
                appointment.MarkPendingPayment();
            }

            appointment.Confirm(nowUtc);
            await ReleaseHoldAsync(appointment.Id, cancellationToken).ConfigureAwait(false);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (ConcurrencyConflictException)
        {
            return Failure("Appointment.Conflict", "The appointment was modified by another request.", ErrorType.Conflict);
        }

        await _cacheInvalidator.InvalidateProviderAsync(
            appointment.ProviderId,
            serviceId: appointment.ServiceId,
            fromDate: DateOnly.FromDateTime(appointment.StartUtc),
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<AppointmentDto>.Success(AppointmentMapper.ToDto(appointment));
    }

    private async Task<Error?> CheckAccessAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        var patients = await _patients.ListAsync(
            new AppointmentSpecifications.PatientByUser(_currentUser.UserId ?? Guid.Empty),
            cancellationToken).ConfigureAwait(false);
        return AppointmentAccessGuard.Check(appointment, patients.Count > 0 ? patients[0].Id : Guid.Empty, _currentUser);
    }

    private async Task ReleaseHoldAsync(Guid appointmentId, CancellationToken cancellationToken)
    {
        var holds = await _holds.ListAsync(new HoldByAppointment(appointmentId), cancellationToken).ConfigureAwait(false);
        foreach (var hold in holds.Where(h => h.Status == SlotHoldStatus.Active))
        {
            hold.Release();
        }
    }

    private static Result<AppointmentDto> Failure(string code, string message, ErrorType type)
        => Result<AppointmentDto>.Failure(new Error(code, message, type));

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private sealed class HoldByAppointment : Specification<SlotHold>
    {
        public HoldByAppointment(Guid appointmentId)
        {
            Criteria = h => h.AppointmentId == appointmentId && !h.IsDeleted;
            EnableTracking();
        }
    }
}
