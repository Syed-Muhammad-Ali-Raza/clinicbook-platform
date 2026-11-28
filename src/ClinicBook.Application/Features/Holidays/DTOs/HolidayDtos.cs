namespace ClinicBook.Application.Features.Holidays.DTOs;

public sealed record HolidayDto(Guid Id, Guid ClinicId, DateOnly Date, string Name);
public sealed record CreateHolidayRequest(DateOnly Date, string Name);
