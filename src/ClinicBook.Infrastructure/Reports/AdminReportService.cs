using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using ClinicBook.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ClinicBook.Infrastructure.Reports;

/// <summary>
/// Computes administrative reports with EF Core. Amounts are grouped by ISO currency;
/// no foreign-exchange conversion is performed.
/// </summary>
public sealed class AdminReportService : IAdminReportService
{
    private readonly AppDbContext _db;

    /// <summary>Initializes the service.</summary>
    public AdminReportService(AppDbContext db) => _db = db;

    /// <inheritdoc />
    public async Task<AdminDashboardSummaryDto> GetDashboardSummaryAsync(
        DateTime fromUtc,
        DateTime toUtc,
        Guid? clinicId,
        CancellationToken cancellationToken = default)
    {
        var revenue = await GetRevenueReportAsync(fromUtc, toUtc, clinicId, cancellationToken).ConfigureAwait(false);
        var noShows = await GetNoShowReportAsync(fromUtc, toUtc, clinicId, cancellationToken).ConfigureAwait(false);
        var utilization = await GetUtilizationReportAsync(fromUtc, toUtc, clinicId, null, cancellationToken).ConfigureAwait(false);
        var appointments = await GetAppointmentsAsync(fromUtc, toUtc, clinicId, cancellationToken).ConfigureAwait(false);

        var bookings = appointments.Count(static a =>
            a.Status is AppointmentStatus.Confirmed or AppointmentStatus.Completed or AppointmentStatus.NoShow);

        return new AdminDashboardSummaryDto(
            fromUtc,
            toUtc,
            clinicId,
            revenue.TotalsByCurrency,
            bookings,
            noShows.Completed,
            utilization.UtilizationPercent,
            noShows.NoShowRatePercent);
    }

    /// <inheritdoc />
    public async Task<RevenueReportDto> GetRevenueReportAsync(
        DateTime fromUtc,
        DateTime toUtc,
        Guid? clinicId,
        CancellationToken cancellationToken = default)
    {
        var appointments = await GetAppointmentsAsync(fromUtc, toUtc, clinicId, cancellationToken).ConfigureAwait(false);
        var appointmentIds = appointments.Select(static a => a.Id).ToHashSet();

        var payments = appointmentIds.Count == 0
            ? []
            : await _db.Payments
                .AsNoTracking()
                .Where(p =>
                    appointmentIds.Contains(p.AppointmentId) &&
                    p.PaidAtUtc.HasValue &&
                    p.PaidAtUtc >= fromUtc &&
                    p.PaidAtUtc <= toUtc &&
                    (p.Status == PaymentStatus.Succeeded ||
                     p.Status == PaymentStatus.PartiallyRefunded ||
                     p.Status == PaymentStatus.Refunded))
                .ToListAsync(cancellationToken).ConfigureAwait(false);

        var totals = payments
            .GroupBy(static p => NormalizeCurrency(p.CurrencyCode))
            .Select(static g => BuildMoney(g.Key, g))
            .OrderBy(static m => m.CurrencyCode, StringComparer.Ordinal)
            .ToList();

        var points = payments
            .GroupBy(p => (Date: NormalizeUtc(p.PaidAtUtc!.Value).Date, Currency: NormalizeCurrency(p.CurrencyCode)))
            .Select(g => new RevenuePointDto(
                g.Key.Date,
                g.Key.Currency,
                g.Sum(static p => p.AmountMinor),
                g.Sum(static p => p.RefundedMinor),
                g.Sum(static p => p.AmountMinor - p.RefundedMinor)))
            .OrderBy(static p => p.DateUtc)
            .ThenBy(static p => p.CurrencyCode, StringComparer.Ordinal)
            .ToList();

        return new RevenueReportDto(fromUtc, toUtc, clinicId, totals, points);
    }

    /// <inheritdoc />
    public async Task<NoShowReportDto> GetNoShowReportAsync(
        DateTime fromUtc,
        DateTime toUtc,
        Guid? clinicId,
        CancellationToken cancellationToken = default)
    {
        var appointments = await GetAppointmentsAsync(fromUtc, toUtc, clinicId, cancellationToken).ConfigureAwait(false);
        var completed = appointments.Count(static a => a.Status == AppointmentStatus.Completed);
        var noShows = appointments.Count(static a => a.Status == AppointmentStatus.NoShow);
        var finalized = completed + noShows;
        var rate = finalized == 0 ? 0m : Math.Round(noShows * 100m / finalized, 2, MidpointRounding.AwayFromZero);

        return new NoShowReportDto(fromUtc, toUtc, clinicId, completed, noShows, rate);
    }

    /// <inheritdoc />
    public async Task<UtilizationReportDto> GetUtilizationReportAsync(
        DateTime fromUtc,
        DateTime toUtc,
        Guid? clinicId,
        Guid? providerId,
        CancellationToken cancellationToken = default)
    {
        var appointments = await GetAppointmentsAsync(fromUtc, toUtc, clinicId, cancellationToken).ConfigureAwait(false);
        var bookedMinutes = appointments
            .Where(static a => a.Status is AppointmentStatus.Confirmed or AppointmentStatus.Completed or AppointmentStatus.NoShow)
            .Sum(static a => (int)Math.Round((a.EndUtc - a.StartUtc).TotalMinutes, MidpointRounding.AwayFromZero));

        var providers = await _db.Providers
            .AsNoTracking()
            .Where(p =>
                p.IsActive &&
                (!clinicId.HasValue || p.ClinicId == clinicId.Value) &&
                (!providerId.HasValue || p.Id == providerId.Value))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        if (providers.Count == 0)
        {
            return new UtilizationReportDto(fromUtc, toUtc, clinicId, providerId, bookedMinutes, 0, 0m);
        }

        var providerIds = providers.Select(static p => p.Id).ToHashSet();
        var clinicIds = providers.Select(static p => p.ClinicId).ToHashSet();
        var timeZoneByClinic = await _db.Clinics
            .AsNoTracking()
            .Where(c => clinicIds.Contains(c.Id))
            .Select(c => new { c.Id, c.TimeZone })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var zoneLookup = timeZoneByClinic.ToDictionary(static x => x.Id, static x => x.TimeZone);
        var schedules = await _db.WorkingSchedules
            .AsNoTracking()
            .Include(static s => s.Breaks)
            .Where(s => s.IsActive && providerIds.Contains(s.ProviderId))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var timeOffs = await _db.TimeOffs
            .AsNoTracking()
            .Where(t => providerIds.Contains(t.ProviderId) && t.StartUtc < toUtc && t.EndUtc > fromUtc)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var minDate = DateOnly.FromDateTime(fromUtc.Date);
        var maxDate = DateOnly.FromDateTime(toUtc.Date);
        var holidays = await _db.Holidays
            .AsNoTracking()
            .Where(h => clinicIds.Contains(h.ClinicId) && h.Date >= minDate && h.Date <= maxDate)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var availableMinutes = 0;
        for (var date = DateOnly.FromDateTime(fromUtc.Date); date <= maxDate; date = date.AddDays(1))
        {
            foreach (var provider in providers)
            {
                if (holidays.Any(h => h.ClinicId == provider.ClinicId && h.Date == date))
                {
                    continue;
                }

                zoneLookup.TryGetValue(provider.ClinicId, out var timeZoneId);
                foreach (var schedule in schedules.Where(s => s.ProviderId == provider.Id && s.DayOfWeek == date.DayOfWeek))
                {
                    var window = ToUtcWindow(date, schedule.StartTime, schedule.EndTime, timeZoneId);
                    var intervals = new List<TimeInterval> { window };

                    foreach (var scheduleBreak in schedule.Breaks)
                    {
                        var breakWindow = ToUtcWindow(date, scheduleBreak.StartTime, scheduleBreak.EndTime, timeZoneId);
                        intervals = Subtract(intervals, breakWindow).ToList();
                    }

                    foreach (var timeOff in timeOffs.Where(t => t.ProviderId == provider.Id))
                    {
                        intervals = Subtract(intervals, new TimeInterval(timeOff.StartUtc, timeOff.EndUtc)).ToList();
                    }

                    foreach (var interval in intervals)
                    {
                        var start = interval.StartUtc < fromUtc ? fromUtc : interval.StartUtc;
                        var end = interval.EndUtc > toUtc ? toUtc : interval.EndUtc;
                        if (end > start)
                        {
                            availableMinutes += (int)Math.Round((end - start).TotalMinutes, MidpointRounding.AwayFromZero);
                        }
                    }
                }
            }
        }

        var percent = availableMinutes == 0
            ? 0m
            : Math.Round(bookedMinutes * 100m / availableMinutes, 2, MidpointRounding.AwayFromZero);

        return new UtilizationReportDto(fromUtc, toUtc, clinicId, providerId, bookedMinutes, availableMinutes, percent);
    }

    private async Task<List<Appointment>> GetAppointmentsAsync(
        DateTime fromUtc,
        DateTime toUtc,
        Guid? clinicId,
        CancellationToken cancellationToken)
        => await _db.Appointments
            .AsNoTracking()
            .Where(a =>
                a.StartUtc >= fromUtc &&
                a.StartUtc <= toUtc &&
                (!clinicId.HasValue || a.ClinicId == clinicId.Value))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

    private static MoneyDto BuildMoney(string currency, IEnumerable<Payment> payments)
    {
        var gross = payments.Sum(static p => p.AmountMinor);
        var refunded = payments.Sum(static p => p.RefundedMinor);
        return new MoneyDto(currency, gross, refunded, gross - refunded);
    }

    private static string NormalizeCurrency(string currency)
        => string.IsNullOrWhiteSpace(currency) ? "USD" : currency.Trim().ToUpperInvariant();

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static TimeInterval ToUtcWindow(DateOnly date, TimeOnly start, TimeOnly end, string? timeZoneId)
    {
        var localStart = date.ToDateTime(start, DateTimeKind.Unspecified);
        var localEnd = date.ToDateTime(end, DateTimeKind.Unspecified);
        var zone = ResolveZone(timeZoneId);

        DateTime utcStart;
        DateTime utcEnd;
        try
        {
            utcStart = TimeZoneInfo.ConvertTimeToUtc(localStart, zone);
            utcEnd = TimeZoneInfo.ConvertTimeToUtc(localEnd, zone);
        }
        catch (ArgumentException)
        {
            utcStart = DateTime.SpecifyKind(localStart, DateTimeKind.Utc);
            utcEnd = DateTime.SpecifyKind(localEnd, DateTimeKind.Utc);
        }

        if (utcEnd <= utcStart)
        {
            utcEnd = utcEnd.AddDays(1);
        }

        return new TimeInterval(utcStart, utcEnd);
    }

    private static TimeZoneInfo ResolveZone(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    private static IEnumerable<TimeInterval> Subtract(IReadOnlyList<TimeInterval> source, TimeInterval exclusion)
    {
        foreach (var interval in source)
        {
            if (!interval.Overlaps(exclusion))
            {
                yield return interval;
                continue;
            }

            if (exclusion.StartUtc > interval.StartUtc)
            {
                yield return new TimeInterval(interval.StartUtc, exclusion.StartUtc);
            }

            if (exclusion.EndUtc < interval.EndUtc)
            {
                yield return new TimeInterval(exclusion.EndUtc, interval.EndUtc);
            }
        }
    }

    private sealed record TimeInterval(DateTime StartUtc, DateTime EndUtc)
    {
        public bool Overlaps(TimeInterval other)
            => StartUtc < other.EndUtc && other.StartUtc < EndUtc;
    }
}
