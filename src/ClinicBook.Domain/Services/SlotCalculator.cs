namespace ClinicBook.Domain.Services;

/// <summary>
/// Pure, deterministic slot generation. All decisions come from the request; no clock or I/O is used.
/// </summary>
public static class SlotCalculator
{
    /// <summary>
    /// Generates bookable slots by subtracting breaks, exclusions, minimum notice, and maximum advance boundaries.
    /// </summary>
    /// <param name="request">Slot calculation inputs.</param>
    /// <returns>Slots ordered by UTC start.</returns>
    public static IReadOnlyList<AvailableSlot> Calculate(SlotCalculationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.DurationMinutes <= 0 || request.MaximumAdvanceDays < 0)
        {
            return [];
        }

        var duration = TimeSpan.FromMinutes(request.DurationMinutes);
        var step = TimeSpan.FromMinutes(request.DurationMinutes + Math.Max(0, request.BufferMinutes));
        var earliestStart = request.UtcNow.AddMinutes(Math.Max(0, request.MinimumNoticeMinutes));
        var latestEnd = request.UtcNow.AddDays(request.MaximumAdvanceDays);

        var working = ToUtcIntervals(request.WorkingWindows, request.ClinicTimeZone);
        var exclusions = ToUtcIntervals(request.Breaks, request.ClinicTimeZone);
        exclusions.AddRange(Normalize(request.UnavailableUtc));
        var available = Subtract(working, exclusions);

        var slots = new List<AvailableSlot>();
        foreach (var window in available)
        {
            var candidate = window.StartUtc;
            while (candidate <= window.EndUtc - duration && candidate <= latestEnd)
            {
                var end = candidate.Add(duration);
                if (candidate >= earliestStart && end <= latestEnd)
                {
                    slots.Add(new AvailableSlot(
                        candidate,
                        end,
                        ClinicTimeZoneConverter.ToLocal(candidate, request.ClinicTimeZone),
                        ClinicTimeZoneConverter.ToLocal(end, request.ClinicTimeZone)));
                }

                candidate = candidate.Add(step);
            }
        }

        return slots.OrderBy(s => s.StartUtc).ToList();
    }

    private static List<UtcInterval> ToUtcIntervals(IReadOnlyList<LocalInterval> intervals, TimeZoneInfo timeZone)
    {
        var result = new List<UtcInterval>();
        foreach (var interval in intervals)
        {
            if (ClinicTimeZoneConverter.TryToUtc(interval.StartLocal, timeZone, out var start) &&
                ClinicTimeZoneConverter.TryToUtc(interval.EndLocal, timeZone, out var end) &&
                end > start)
            {
                result.Add(new UtcInterval(start, end));
            }
        }

        return result;
    }

    private static List<UtcInterval> Normalize(IReadOnlyList<UtcInterval> intervals)
    {
        var result = new List<UtcInterval>();
        foreach (var interval in intervals)
        {
            var start = NormalizeUtc(interval.StartUtc);
            var end = NormalizeUtc(interval.EndUtc);
            if (end > start)
            {
                result.Add(new UtcInterval(start, end));
            }
        }

        return result;
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private static List<UtcInterval> Subtract(IEnumerable<UtcInterval> source, IReadOnlyList<UtcInterval> exclusions)
    {
        var current = Normalize(source.ToList());
        foreach (var exclusion in exclusions.OrderBy(e => e.StartUtc))
        {
            var next = new List<UtcInterval>();
            foreach (var interval in current)
            {
                if (exclusion.EndUtc <= interval.StartUtc || exclusion.StartUtc >= interval.EndUtc)
                {
                    next.Add(interval);
                    continue;
                }

                if (exclusion.StartUtc > interval.StartUtc)
                {
                    next.Add(new UtcInterval(interval.StartUtc, exclusion.StartUtc));
                }

                if (exclusion.EndUtc < interval.EndUtc)
                {
                    next.Add(new UtcInterval(exclusion.EndUtc, interval.EndUtc));
                }
            }

            current = next;
        }

        return current.Where(i => i.EndUtc > i.StartUtc).OrderBy(i => i.StartUtc).ToList();
    }
}
