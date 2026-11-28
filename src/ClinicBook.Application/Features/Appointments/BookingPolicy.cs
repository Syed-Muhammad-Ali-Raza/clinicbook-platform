using ClinicBook.Application.Common.Options;

namespace ClinicBook.Application.Features.Appointments;

/// <summary>
/// Pure cancellation/refund policy calculations shared by booking handlers.
/// </summary>
public static class BookingPolicy
{
    /// <summary>
    /// Calculates the refund due for a cancellation, using a linear taper between the
    /// full-refund and no-refund notice thresholds.
    /// </summary>
    public static long CalculateRefundMinor(long priceMinor, DateTime startUtc, DateTime nowUtc, SlotEngineOptions options)
    {
        if (priceMinor <= 0)
        {
            return 0;
        }

        var start = NormalizeUtc(startUtc);
        var now = NormalizeUtc(nowUtc);
        var noticeMinutes = (start - now).TotalMinutes;
        var fullNotice = Math.Max(1, options.FullRefundNoticeMinutes);
        var noRefundNotice = Math.Clamp(options.NoRefundNoticeMinutes, 0, fullNotice - 1);

        if (noticeMinutes >= fullNotice)
        {
            return priceMinor;
        }

        if (noticeMinutes <= noRefundNotice)
        {
            return 0;
        }

        var fraction = (noticeMinutes - noRefundNotice) / (double)(fullNotice - noRefundNotice);
        return (long)Math.Round(priceMinor * fraction, MidpointRounding.AwayFromZero);
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
