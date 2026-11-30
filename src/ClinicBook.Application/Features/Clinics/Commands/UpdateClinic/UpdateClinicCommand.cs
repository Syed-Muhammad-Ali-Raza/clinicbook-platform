using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Clinics.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Clinics.Commands.UpdateClinic;

/// <summary>Updates an existing clinic.</summary>
public sealed record UpdateClinicCommand(
    Guid Id,
    string Name,
    string? Address,
    string? Phone,
    string? Email,
    string TimeZone,
    bool IsActive)
    : ICommand<Result<ClinicDto>>, ITransactionalCommand, IAuthorizedRequest
{
    /// <inheritdoc />
    public IReadOnlyCollection<string> Roles => ["Admin"];
}
