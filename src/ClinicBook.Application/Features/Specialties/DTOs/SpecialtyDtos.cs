namespace ClinicBook.Application.Features.Specialties.DTOs;

public sealed record SpecialtyDto(Guid Id, string Name, string? Description);
public sealed record CreateSpecialtyRequest(string Name, string? Description);
