namespace ClinicBook.Application.Features.Schedules.DTOs;

public sealed record ScheduleBreakDto(Guid? Id, TimeOnly StartTime, TimeOnly EndTime, string? Label);
public sealed record WorkingScheduleDto(Guid Id, DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, bool IsActive, IReadOnlyList<ScheduleBreakDto> Breaks);
public sealed record UpsertScheduleDayRequest(DayOfWeek DayOfWeek, TimeOnly StartTime, TimeOnly EndTime, bool IsActive = true, IReadOnlyList<ScheduleBreakDto>? Breaks = null);
public sealed record UpsertProviderScheduleRequest(IReadOnlyList<UpsertScheduleDayRequest> Days);
public sealed record ProviderScheduleDto(Guid ProviderId, IReadOnlyList<WorkingScheduleDto> Days);
