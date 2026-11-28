namespace ClinicBook.Application.Features.Schedules.DTOs;

/// <summary>Cached, timezone-neutral slot data.</summary>
public sealed record RawSlotDto(DateTime StartUtc, DateTime EndUtc, DateTime ClinicStartLocal, DateTime ClinicEndLocal);

/// <summary>Cached availability payload for a provider/date/service.</summary>
public sealed record ProviderSlotsData(
    Guid ProviderId,
    DateOnly Date,
    Guid ServiceId,
    string ClinicTimeZoneId,
    IReadOnlyList<RawSlotDto> Slots);

/// <summary>A slot prepared for display in the requested time zone.</summary>
public sealed record AvailableSlotDto(
    DateTime StartUtc,
    DateTime EndUtc,
    DateTimeOffset DisplayStart,
    DateTimeOffset DisplayEnd,
    TimeOnly ClinicLocalStart,
    TimeOnly ClinicLocalEnd);

/// <summary>Availability response.</summary>
public sealed record ProviderSlotsDto(
    Guid ProviderId,
    DateOnly Date,
    Guid ServiceId,
    string TimeZoneId,
    IReadOnlyList<AvailableSlotDto> Slots);
