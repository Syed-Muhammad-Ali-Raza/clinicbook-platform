namespace ClinicBook.Domain.Services;

/// <summary>
/// Pure time-zone conversion helpers used by the slot engine.
/// Ambiguous local times resolve to the first occurrence (larger UTC offset); invalid local times are skipped.
/// </summary>
public static class ClinicTimeZoneConverter
{
    /// <summary>Converts a local time to UTC.</summary>
    public static bool TryToUtc(DateTime local, TimeZoneInfo timeZone, out DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(timeZone);

        if (local.Kind == DateTimeKind.Utc)
        {
            utc = local;
            return true;
        }

        var unspecified = local.Kind == DateTimeKind.Local
            ? DateTime.SpecifyKind(local, DateTimeKind.Unspecified)
            : local;

        if (timeZone.IsInvalidTime(unspecified))
        {
            utc = default;
            return false;
        }

        if (timeZone.IsAmbiguousTime(unspecified))
        {
            var offset = timeZone.GetAmbiguousTimeOffsets(unspecified).Max();
            utc = new DateTimeOffset(unspecified, offset).UtcDateTime;
            return true;
        }

        utc = TimeZoneInfo.ConvertTimeToUtc(unspecified, timeZone);
        return true;
    }

    /// <summary>Converts a UTC time to clinic-local time.</summary>
    public static DateTime ToLocal(DateTime utc, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);
        var normalized = utc.Kind == DateTimeKind.Unspecified
            ? DateTime.SpecifyKind(utc, DateTimeKind.Utc)
            : utc;
        return TimeZoneInfo.ConvertTimeFromUtc(normalized, timeZone);
    }

    /// <summary>Resolves a time-zone identifier with a deterministic fallback.</summary>
    public static TimeZoneInfo Resolve(string? timeZoneId, TimeZoneInfo fallback)
    {
        ArgumentNullException.ThrowIfNull(fallback);
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return fallback;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId.Trim());
        }
        catch (TimeZoneNotFoundException)
        {
            return fallback;
        }
        catch (InvalidTimeZoneException)
        {
            return fallback;
        }
    }
}
