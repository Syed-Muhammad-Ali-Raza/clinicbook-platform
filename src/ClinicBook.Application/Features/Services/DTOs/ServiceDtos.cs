namespace ClinicBook.Application.Features.Services.DTOs;

public sealed record ServiceDto(Guid Id, Guid ClinicId, Guid? ProviderId, string Name, string? Description, int DurationMinutes, long PriceMinor, string CurrencyCode, bool IsActive);
public sealed record CreateServiceRequest(Guid ClinicId, Guid? ProviderId, string Name, string? Description, int DurationMinutes, long PriceMinor, string CurrencyCode, bool IsActive = true);
