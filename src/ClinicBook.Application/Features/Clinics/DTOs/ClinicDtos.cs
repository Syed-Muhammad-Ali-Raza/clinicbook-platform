namespace ClinicBook.Application.Features.Clinics.DTOs;

public sealed record ClinicDto(Guid Id, string Name, string? Address, string? Phone, string? Email, string TimeZone, bool IsActive);
public sealed record CreateClinicRequest(string Name, string? Address, string? Phone, string? Email, string TimeZone, bool IsActive = true);
public sealed record UpdateClinicRequest(string Name, string? Address, string? Phone, string? Email, string TimeZone, bool IsActive);
