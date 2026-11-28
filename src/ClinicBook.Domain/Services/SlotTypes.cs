namespace ClinicBook.Domain.Services;

/// <summary>
/// A local-time interval with <see cref="DateTimeKind.Unspecified"/> boundaries.
/// </summary>
/// <param name="StartLocal">Local start.</param>
/// <param name="EndLocal">Local end.</param>
public sealed record LocalInterval(DateTime StartLocal, DateTime EndLocal);

/// <summary>
/// A UTC interval used for exclusions such as time off, holidays, appointments, and holds.
/// </summary>
/// <param name="StartUtc">UTC start.</param>
/// <param name="EndUtc">UTC end.</param>
public sealed record UtcInterval(DateTime StartUtc, DateTime EndUtc);

/// <summary>
/// A generated bookable slot with both UTC and clinic-local representations.
/// </summary>
/// <param name="StartUtc">UTC start.</param>
/// <param name="EndUtc">UTC end.</param>
/// <param name="StartLocal">Clinic-local start.</param>
/// <param name="EndLocal">Clinic-local end.</param>
public sealed record AvailableSlot(DateTime StartUtc, DateTime EndUtc, DateTime StartLocal, DateTime EndLocal);

/// <summary>
/// Deterministic inputs for <see cref="SlotCalculator"/>.
/// </summary>
/// <param name="ClinicTimeZone">IANA/Windows time zone for the clinic.</param>
/// <param name="UtcNow">Current UTC time supplied by the application clock.</param>
/// <param name="DurationMinutes">Service duration in minutes.</param>
/// <param name="BufferMinutes">Buffer after each slot in minutes.</param>
/// <param name="MinimumNoticeMinutes">Minimum notice before a slot can be booked.</param>
/// <param name="MaximumAdvanceDays">Maximum number of days a slot may be booked in advance.</param>
/// <param name="WorkingWindows">Local working windows for the requested date (may cross midnight).</param>
/// <param name="Breaks">Local break windows to subtract.</param>
/// <param name="UnavailableUtc">UTC intervals to subtract (time off, holidays, busy slots).</param>
public sealed record SlotCalculationRequest(
    TimeZoneInfo ClinicTimeZone,
    DateTime UtcNow,
    int DurationMinutes,
    int BufferMinutes,
    int MinimumNoticeMinutes,
    int MaximumAdvanceDays,
    IReadOnlyList<LocalInterval> WorkingWindows,
    IReadOnlyList<LocalInterval> Breaks,
    IReadOnlyList<UtcInterval> UnavailableUtc);
