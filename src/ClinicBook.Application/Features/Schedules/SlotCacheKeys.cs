using System.Globalization;

namespace ClinicBook.Application.Features.Schedules;

/// <summary>
/// Cache key helpers shared by availability queries and invalidation.
/// </summary>
public static class SlotCacheKeys
{
    private const string Prefix = "clinicbook:slots";

    /// <summary>Availability cache duration (30 seconds).</summary>
    public static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);

    /// <summary>Builds the cache key for one provider/date/service combination.</summary>
    public static string Build(Guid providerId, DateOnly date, Guid serviceId)
        => string.Format(CultureInfo.InvariantCulture, "{0}:{1:D}:{2:yyyy-MM-dd}:{3:D}", Prefix, providerId, date, serviceId);

    /// <summary>Builds all cache keys for a date range and set of services.</summary>
    public static IEnumerable<string> BuildRange(Guid providerId, DateOnly fromDate, int days, IEnumerable<Guid> serviceIds)
    {
        ArgumentNullException.ThrowIfNull(serviceIds);
        var services = serviceIds.Distinct().ToList();
        for (var offset = 0; offset <= Math.Max(0, days); offset++)
        {
            var date = fromDate.AddDays(offset);
            foreach (var serviceId in services)
            {
                yield return Build(providerId, date, serviceId);
            }
        }
    }
}
