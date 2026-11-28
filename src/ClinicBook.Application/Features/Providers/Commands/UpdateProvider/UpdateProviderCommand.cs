using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Providers.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Providers.Commands.UpdateProvider;

public sealed record UpdateProviderCommand(Guid Id, string DisplayName, string? Bio, bool IsActive, bool AcceptsNewPatients, IReadOnlyList<Guid>? SpecialtyIds)
    : IRequest<Result<ProviderDto>>, IAuthorizedRequest, ITransactionalCommand
{
    public IReadOnlyCollection<string> Roles => ["Admin", "ClinicManager"];
}
