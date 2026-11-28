namespace ClinicBook.Application.Features.TimeOffs.DTOs;

public sealed record TimeOffDto(Guid Id, Guid ProviderId, DateTime StartUtc, DateTime EndUtc, string? Reason);
public sealed record CreateTimeOffRequest(DateTime StartUtc, DateTime EndUtc, string? Reason);
