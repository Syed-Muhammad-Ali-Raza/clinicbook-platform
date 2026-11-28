using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Providers.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Providers.Commands.CreateProvider;

public sealed record CreateProviderCommand(Guid ClinicId, Guid? UserId, string DisplayName, string? Bio, bool IsActive, bool AcceptsNewPatients, IReadOnlyList<Guid>? SpecialtyIds)
    : IRequest<Result<ProviderDto>>, IAuthorizedRequest, ITransactionalCommand
{
    public IReadOnlyCollection<string> Roles => ["Admin", "ClinicManager"];
}
