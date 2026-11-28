namespace ClinicBook.Application.Features.Providers.DTOs;

public sealed record ProviderDto(
    Guid Id,
    Guid ClinicId,
    Guid? UserId,
    string DisplayName,
    string? Bio,
    bool IsActive,
    bool AcceptsNewPatients,
    IReadOnlyList<ProviderSpecialtyDto> Specialties,
    IReadOnlyList<ProviderServiceDto> Services);

public sealed record ProviderSpecialtyDto(Guid Id, string Name);
public sealed record ProviderServiceDto(Guid Id, string Name, int DurationMinutes, long PriceMinor, string CurrencyCode, bool IsActive);
public sealed record CreateProviderRequest(Guid ClinicId, Guid? UserId, string DisplayName, string? Bio, bool IsActive = true, bool AcceptsNewPatients = true, IReadOnlyList<Guid>? SpecialtyIds = null);
public sealed record UpdateProviderRequest(string DisplayName, string? Bio, bool IsActive, bool AcceptsNewPatients, IReadOnlyList<Guid>? SpecialtyIds = null);
