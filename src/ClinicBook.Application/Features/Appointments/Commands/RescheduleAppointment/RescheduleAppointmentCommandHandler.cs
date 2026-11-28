using ClinicBook.Application.Common.Exceptions;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Application.Features.Payments;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Application.Features.Schedules.Queries.GetProviderSlotsRaw;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using ClinicBook.Domain.Services;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Appointments.Commands.RescheduleAppointment;

/// <summary>
/// Replaces an unpaid held appointment with a new hold at another available slot.
/// </summary>
public sealed class RescheduleAppointmentCommandHandler : IRequestHandler<RescheduleAppointmentCommand, Result<AppointmentDto>>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Clinic> _clinics;
    private readonly IRepository<SlotHold> _holds;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<Payment> _payments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly ISender _sender;
    private readonly ISlotLock _slotLock;
    private readonly ISlotCacheInvalidator _cacheInvalidator;
    private readonly IOptions<SlotEngineOptions> _options;

    /// <summary>Initializes the handler.</summary>
    public RescheduleAppointmentCommandHandler(
        IRepository<Appointment> appointments,
        IRepository<Clinic> clinics,
        IRepository<SlotHold> holds,
        IRepository<Patient> patients,
        IRepository<Payment> payments,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        ISender sender,
        ISlotLock slotLock,
        ISlotCacheInvalidator cacheInvalidator,
        IOptions<SlotEngineOptions> options)
    {
        _appointments = appointments;
        _clinics = clinics;
        _holds = holds;
        _patients = patients;
        _payments = payments;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _sender = sender;
        _slotLock = slotLock;
        _cacheInvalidator = cacheInvalidator;
        _options = options;
    }

    /// <inheritdoc />
    public async Task<Result<AppointmentDto>> Handle(RescheduleAppointmentCommand request, CancellationToken cancellationToken)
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

        if (appointment.Status != AppointmentStatus.Held)
        {
            return Failure("Appointment.InvalidState", "Only held appointments can be rescheduled. Cancel and rebook a paid appointment instead.", ErrorType.Conflict);
        }

        if (appointment.RescheduleCount >= Math.Max(0, _options.Value.MaxReschedules))
        {
            return Failure("Appointment.RescheduleLimit", "The reschedule limit has been reached.", ErrorType.Validation);
        }

        var payments = await _payments.ListAsync(new PaymentSpecifications.ByAppointment(appointment.Id), cancellationToken).ConfigureAwait(false);
        if (payments.Count > 0)
        {
            return Failure("Appointment.InvalidState", "Cancel the existing payment before rescheduling.", ErrorType.Conflict);
        }

        var nowUtc = NormalizeUtc(_clock.UtcNow);
        var startUtc = NormalizeUtc(request.StartUtc);
        var clinic = await _clinics.GetByIdAsync(appointment.ClinicId, cancellationToken).ConfigureAwait(false);
        var timeZone = ClinicTimeZoneConverter.Resolve(clinic?.TimeZone ?? "UTC", TimeZoneInfo.Utc);
        var availability = await _sender.Send(
            new GetProviderSlotsRawQuery(
                appointment.ProviderId,
                DateOnly.FromDateTime(ClinicTimeZoneConverter.ToLocal(startUtc, timeZone)),
                appointment.ServiceId),
            cancellationToken).ConfigureAwait(false);
        if (availability.IsFailure)
        {
            return Result<AppointmentDto>.Failure(availability.Error!);
        }

        var slot = availability.Value!.Slots.FirstOrDefault(s => s.StartUtc == startUtc);
        if (slot is null)
        {
            return Failure("Slot.Unavailable", "The requested slot is not available.", ErrorType.Conflict);
        }

        var endUtc = NormalizeUtc(slot.EndUtc);
        var lockHandle = await _slotLock.AcquireAsync(
            $"provider:{appointment.ProviderId}:slot:{startUtc:O}",
            TimeSpan.FromMinutes(Math.Max(1, _options.Value.HoldMinutes)),
            cancellationToken).ConfigureAwait(false);
        if (lockHandle is null)
        {
            return Failure("Slot.Unavailable", "The requested slot is being booked by another patient.", ErrorType.Conflict);
        }

        using (lockHandle)
        {
            var conflicts = await _appointments.ListAsync(
                new AppointmentSpecifications.OverlappingAppointments(appointment.ProviderId, startUtc, endUtc),
                cancellationToken).ConfigureAwait(false);
            var holds = await _holds.ListAsync(
                new AppointmentSpecifications.OverlappingHolds(appointment.ProviderId, startUtc, endUtc, nowUtc),
                cancellationToken).ConfigureAwait(false);
            if (conflicts.Any(a => a.Id != appointment.Id) || holds.Count > 0)
            {
                return Failure("Slot.Unavailable", "The requested slot was just booked.", ErrorType.Conflict);
            }

            var replacement = Appointment.Hold(
                appointment.ClinicId,
                appointment.ProviderId,
                appointment.ServiceId,
                appointment.PatientId,
                startUtc,
                endUtc,
                appointment.PriceMinor,
                appointment.CurrencyCode,
                nowUtc,
                appointment.RescheduleCount + 1,
                appointment.Id);
            var hold = SlotHold.Create(
                replacement.Id,
                appointment.ProviderId,
                startUtc,
                endUtc,
                nowUtc.AddMinutes(Math.Max(1, _options.Value.HoldMinutes)));

            appointment.Cancel("Rescheduled", nowUtc);
            appointment.RecordRescheduled(replacement.Id, nowUtc);
            await ReleaseHoldAsync(appointment.Id, cancellationToken).ConfigureAwait(false);
            await _appointments.AddAsync(replacement, cancellationToken).ConfigureAwait(false);
            await _holds.AddAsync(hold, cancellationToken).ConfigureAwait(false);

            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (ConcurrencyConflictException)
            {
                return Failure("Slot.Unavailable", "The requested slot was just booked.", ErrorType.Conflict);
            }

            await _cacheInvalidator.InvalidateProviderAsync(
                appointment.ProviderId,
                serviceId: appointment.ServiceId,
                fromDate: DateOnly.FromDateTime(appointment.StartUtc),
                cancellationToken: cancellationToken).ConfigureAwait(false);
            await _cacheInvalidator.InvalidateProviderAsync(
                appointment.ProviderId,
                serviceId: appointment.ServiceId,
                fromDate: DateOnly.FromDateTime(startUtc),
                cancellationToken: cancellationToken).ConfigureAwait(false);

            return Result<AppointmentDto>.Success(AppointmentMapper.ToDto(replacement));
        }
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
        var holds = await _holds.ListAsync(new TrackedHoldByAppointment(appointmentId), cancellationToken).ConfigureAwait(false);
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

    private sealed class TrackedHoldByAppointment : Specification<SlotHold>
    {
        public TrackedHoldByAppointment(Guid appointmentId)
        {
            Criteria = h => h.AppointmentId == appointmentId && !h.IsDeleted;
            EnableTracking();
        }
    }
}
