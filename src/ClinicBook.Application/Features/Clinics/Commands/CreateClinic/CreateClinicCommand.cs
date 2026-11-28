using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Clinics.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Clinics.Commands.CreateClinic;

public sealed record CreateClinicCommand(string Name, string? Address, string? Phone, string? Email, string TimeZone, bool IsActive)
    : IRequest<Result<ClinicDto>>, IAuthorizedRequest, ITransactionalCommand
{
    public IReadOnlyCollection<string> Roles => ["Admin"];
}
