using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Appointments;
using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Services;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Schedules.Queries.GetProviderSlotsRaw;

/// <summary>
/// Builds timezone-neutral availability from schedules, breaks, holidays, time off, and service duration.
/// </summary>
public sealed class GetProviderSlotsRawQueryHandler : IRequestHandler<GetProviderSlotsRawQuery, Result<ProviderSlotsData>>
{
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<Clinic> _clinics;
    private readonly IRepository<Service> _services;
    private readonly IRepository<WorkingSchedule> _schedules;
    private readonly IRepository<Holiday> _holidays;
    private readonly IRepository<TimeOff> _timeOffs;
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<SlotHold> _holds;
    private readonly IClock _clock;
    private readonly IOptions<SlotEngineOptions> _options;

    public GetProviderSlotsRawQueryHandler(
        IRepository<Provider> providers,
        IRepository<Clinic> clinics,
        IRepository<Service> services,
        IRepository<WorkingSchedule> schedules,
        IRepository<Holiday> holidays,
        IRepository<TimeOff> timeOffs,
        IRepository<Appointment> appointments,
        IRepository<SlotHold> holds,
        IClock clock,
        IOptions<SlotEngineOptions> options)
    {
        _providers = providers;
        _clinics = clinics;
        _services = services;
        _schedules = schedules;
        _holidays = holidays;
        _timeOffs = timeOffs;
        _appointments = appointments;
        _holds = holds;
        _clock = clock;
        _options = options;
    }

    public async Task<Result<ProviderSlotsData>> Handle(GetProviderSlotsRawQuery request, CancellationToken cancellationToken)
    {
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
        if (service is null)
        {
            return Failure("Service.NotFound", "Service was not found.", ErrorType.NotFound);
        }

        if (!service.IsActive || service.ClinicId != clinic.Id ||
            (service.ProviderId.HasValue && service.ProviderId.Value != provider.Id))
        {
            return Failure("Service.NotOffered", "Service is not offered by this provider.", ErrorType.Validation);
        }

        var timeZone = ClinicTimeZoneConverter.Resolve(clinic.TimeZone, TimeZoneInfo.Utc);
        var nowUtc = NormalizeUtc(_clock.UtcNow);
        var todayLocal = DateOnly.FromDateTime(ClinicTimeZoneConverter.ToLocal(nowUtc, timeZone));
        if (request.Date < todayLocal || request.Date > todayLocal.AddDays(_options.Value.MaximumAdvanceDays))
        {
            return Failure("Slots.DateOutOfRange", "Requested date is outside the bookable range.", ErrorType.Validation);
        }

        var previousDate = request.Date.AddDays(-1);
        var nextDate = request.Date.AddDays(2);
        if (!ClinicTimeZoneConverter.TryToUtc(previousDate.ToDateTime(TimeOnly.MinValue), timeZone, out var searchStartUtc) ||
            !ClinicTimeZoneConverter.TryToUtc(nextDate.ToDateTime(TimeOnly.MinValue), timeZone, out var searchEndUtc))
        {
            return Failure("Slots.InvalidTimeZone", "Clinic time zone cannot convert the requested date.", ErrorType.Validation);
        }

        var schedules = await _schedules.ListAsync(new SchedulesSpec(provider.Id, request.Date, previousDate), cancellationToken).ConfigureAwait(false);
        var workingWindows = new List<LocalInterval>();
        var localExclusions = new List<LocalInterval>();
        var dayStartLocal = request.Date.ToDateTime(TimeOnly.MinValue);

        foreach (var schedule in schedules)
        {
            var windowDate = schedule.DayOfWeek == request.Date.DayOfWeek ? request.Date : previousDate;
            var startLocal = windowDate.ToDateTime(schedule.StartTime);
            var endLocal = windowDate.ToDateTime(schedule.EndTime);
            if (endLocal <= startLocal)
            {
                endLocal = endLocal.AddDays(1);
            }

            if (endLocal <= dayStartLocal)
            {
                continue;
            }

            workingWindows.Add(new LocalInterval(startLocal, endLocal));

            foreach (var breakEntry in schedule.Breaks.Where(b => !b.IsDeleted))
            {
                var breakStart = windowDate.ToDateTime(breakEntry.StartTime);
                var breakEnd = windowDate.ToDateTime(breakEntry.EndTime);
                if (breakEnd <= breakStart)
                {
                    breakEnd = breakEnd.AddDays(1);
                }

                localExclusions.Add(new LocalInterval(breakStart, breakEnd));
            }
        }

        var holidays = await _holidays.ListAsync(new HolidaysSpec(clinic.Id, previousDate, request.Date), cancellationToken).ConfigureAwait(false);
        foreach (var holiday in holidays)
        {
            localExclusions.Add(new LocalInterval(
                holiday.Date.ToDateTime(TimeOnly.MinValue),
                holiday.Date.AddDays(1).ToDateTime(TimeOnly.MinValue)));
        }

        var timeOffs = await _timeOffs.ListAsync(new TimeOffsSpec(provider.Id, searchStartUtc, searchEndUtc), cancellationToken).ConfigureAwait(false);
        var unavailableUtc = timeOffs
            .Select(t => new UtcInterval(NormalizeUtc(t.StartUtc), NormalizeUtc(t.EndUtc)))
            .ToList();

        var appointments = await _appointments.ListAsync(
            new AppointmentSpecifications.OverlappingAppointments(provider.Id, searchStartUtc, searchEndUtc),
            cancellationToken).ConfigureAwait(false);
        foreach (var appointment in appointments)
        {
            unavailableUtc.Add(new UtcInterval(NormalizeUtc(appointment.StartUtc), NormalizeUtc(appointment.EndUtc)));
        }

        var holds = await _holds.ListAsync(
            new AppointmentSpecifications.OverlappingHolds(provider.Id, searchStartUtc, searchEndUtc, nowUtc),
            cancellationToken).ConfigureAwait(false);
        foreach (var hold in holds)
        {
            unavailableUtc.Add(new UtcInterval(NormalizeUtc(hold.StartUtc), NormalizeUtc(hold.EndUtc)));
        }

        var slots = SlotCalculator.Calculate(new SlotCalculationRequest(
            timeZone,
            nowUtc,
            service.DurationMinutes,
            _options.Value.BufferMinutes,
            _options.Value.MinimumNoticeMinutes,
            _options.Value.MaximumAdvanceDays,
            workingWindows,
            localExclusions,
            unavailableUtc));

        var data = new ProviderSlotsData(
            provider.Id,
            request.Date,
            service.Id,
            timeZone.Id,
            slots.Select(s => new RawSlotDto(s.StartUtc, s.EndUtc, s.StartLocal, s.EndLocal)).ToList());
        return Result<ProviderSlotsData>.Success(data);
    }

    private static Result<ProviderSlotsData> Failure(string code, string message, ErrorType type)
        => Result<ProviderSlotsData>.Failure(new Error(code, message, type));

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private sealed class SchedulesSpec : Specification<WorkingSchedule>
    {
        public SchedulesSpec(Guid providerId, DateOnly date, DateOnly previousDate)
        {
            Criteria = s => s.ProviderId == providerId && s.IsActive &&
                            (s.DayOfWeek == date.DayOfWeek || s.DayOfWeek == previousDate.DayOfWeek);
            AddInclude(s => s.Breaks);
        }
    }

    private sealed class HolidaysSpec : Specification<Holiday>
    {
        public HolidaysSpec(Guid clinicId, DateOnly from, DateOnly to)
            => Criteria = h => h.ClinicId == clinicId && h.Date >= from && h.Date <= to;
    }

    private sealed class TimeOffsSpec : Specification<TimeOff>
    {
        public TimeOffsSpec(Guid providerId, DateTime startUtc, DateTime endUtc)
            => Criteria = t => t.ProviderId == providerId && t.StartUtc < endUtc && t.EndUtc > startUtc;
    }
}
