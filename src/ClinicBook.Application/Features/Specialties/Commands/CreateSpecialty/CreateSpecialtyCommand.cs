using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Specialties.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Specialties.Commands.CreateSpecialty;

public sealed record CreateSpecialtyCommand(string Name, string? Description) : IRequest<Result<SpecialtyDto>>, IAuthorizedRequest, ITransactionalCommand
{
    public IReadOnlyCollection<string> Roles => ["Admin", "ClinicManager"];
}
