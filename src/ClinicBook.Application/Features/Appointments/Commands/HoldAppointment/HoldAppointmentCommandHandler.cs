using ClinicBook.Application.Common.Exceptions;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Appointments.DTOs;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Application.Features.Schedules.Queries.GetProviderSlotsRaw;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Services;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Appointments.Commands.HoldAppointment;

/// <summary>
/// Creates a slot hold and its associated held appointment after rechecking availability.
/// </summary>
public sealed class HoldAppointmentCommandHandler : IRequestHandler<HoldAppointmentCommand, Result<AppointmentDto>>
{
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<Clinic> _clinics;
    private readonly IRepository<Service> _services;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<SlotHold> _holds;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly ISender _sender;
    private readonly ISlotLock _slotLock;
    private readonly ISlotCacheInvalidator _cacheInvalidator;
    private readonly IOptions<SlotEngineOptions> _options;

    /// <summary>Initializes the handler.</summary>
    public HoldAppointmentCommandHandler(
        IRepository<Provider> providers,
        IRepository<Clinic> clinics,
        IRepository<Service> services,
        IRepository<Patient> patients,
        IRepository<Appointment> appointments,
        IRepository<SlotHold> holds,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        ISender sender,
        ISlotLock slotLock,
        ISlotCacheInvalidator cacheInvalidator,
        IOptions<SlotEngineOptions> options)
    {
        _providers = providers;
        _clinics = clinics;
        _services = services;
        _patients = patients;
        _appointments = appointments;
        _holds = holds;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _sender = sender;
        _slotLock = slotLock;
        _cacheInvalidator = cacheInvalidator;
        _options = options;
    }

    /// <inheritdoc />
    public async Task<Result<AppointmentDto>> Handle(HoldAppointmentCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
        {
            return Failure("Appointment.Unauthenticated", "Authentication is required.", ErrorType.Unauthorized);
        }

        var provider = await _providers.GetByIdAsync(request.ProviderId, cancellationToken).ConfigureAwait(false);
        if (provider is null || !provider.IsActive)
        {
            return Failure("Provider.NotFound", "Provider was not found.", ErrorType.NotFound);
        }

        var clinic = await _clinics.GetByIdAsync(provider.ClinicId, cancellationToken).ConfigureAwait(false);
        if (clinic is null)
        {
            return Failure("Clinic.NotFound", "Clinic was not found.", ErrorType.NotFound);
        }

        var service = await _services.GetByIdAsync(request.ServiceId, cancellationToken).ConfigureAwait(false);
        if (service is null || !service.IsActive || service.ClinicId != clinic.Id ||
            (service.ProviderId.HasValue && service.ProviderId.Value != provider.Id))
        {
            return Failure("Service.NotOffered", "Service is not offered by this provider.", ErrorType.Validation);
        }

        var nowUtc = NormalizeUtc(_clock.UtcNow);
        var startUtc = NormalizeUtc(request.StartUtc);
        var timeZone = ClinicTimeZoneConverter.Resolve(clinic.TimeZone, TimeZoneInfo.Utc);
        var localStart = ClinicTimeZoneConverter.ToLocal(startUtc, timeZone);
        var date = DateOnly.FromDateTime(localStart);

        var availability = await _sender.Send(
            new GetProviderSlotsRawQuery(provider.Id, date, service.Id),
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
        var lockKey = $"provider:{provider.Id}:slot:{startUtc:O}";
        var lockHandle = await _slotLock.AcquireAsync(
            lockKey,
            TimeSpan.FromMinutes(Math.Max(1, _options.Value.HoldMinutes)),
            cancellationToken).ConfigureAwait(false);
        if (lockHandle is null)
        {
            return Failure("Slot.Unavailable", "The requested slot is being booked by another patient.", ErrorType.Conflict);
        }

        using (lockHandle)
        {
            if (await HasConflictAsync(provider.Id, startUtc, endUtc, nowUtc, cancellationToken).ConfigureAwait(false))
            {
                return Failure("Slot.Unavailable", "The requested slot was just booked.", ErrorType.Conflict);
            }

            var patient = await GetOrCreatePatientAsync(_currentUser.UserId.Value, clinic.Id, cancellationToken).ConfigureAwait(false);
            var appointment = Appointment.Hold(
                clinic.Id,
                provider.Id,
                service.Id,
                patient.Id,
                startUtc,
                endUtc,
                service.PriceMinor,
                service.CurrencyCode,
                nowUtc);
            var hold = SlotHold.Create(
                appointment.Id,
                provider.Id,
                startUtc,
                endUtc,
                nowUtc.AddMinutes(Math.Max(1, _options.Value.HoldMinutes)));

            await _appointments.AddAsync(appointment, cancellationToken).ConfigureAwait(false);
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
                provider.Id,
                serviceId: service.Id,
                fromDate: date,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return Result<AppointmentDto>.Success(AppointmentMapper.ToDto(appointment));
        }
    }

    private async Task<bool> HasConflictAsync(
        Guid providerId,
        DateTime startUtc,
        DateTime endUtc,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var appointments = await _appointments.ListAsync(
            new AppointmentSpecifications.OverlappingAppointments(providerId, startUtc, endUtc),
            cancellationToken).ConfigureAwait(false);
        if (appointments.Count > 0)
        {
            return true;
        }

        var holds = await _holds.ListAsync(
            new AppointmentSpecifications.OverlappingHolds(providerId, startUtc, endUtc, nowUtc),
            cancellationToken).ConfigureAwait(false);
        return holds.Count > 0;
    }

    private async Task<Patient> GetOrCreatePatientAsync(Guid userId, Guid clinicId, CancellationToken cancellationToken)
    {
        var existing = await _patients.ListAsync(new AppointmentSpecifications.PatientByUser(userId), cancellationToken).ConfigureAwait(false);
        if (existing.Count > 0)
        {
            return existing[0];
        }

        var patient = Patient.Create(userId, clinicId);
        await _patients.AddAsync(patient, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return patient;
    }

    private static Result<AppointmentDto> Failure(string code, string message, ErrorType type)
        => Result<AppointmentDto>.Failure(new Error(code, message, type));

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
