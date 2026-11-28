using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.TimeOffs.Commands.DeleteTimeOff;

public sealed record DeleteTimeOffCommand(Guid ProviderId, Guid TimeOffId) : IRequest<Result>, IAuthorizedRequest, ITransactionalCommand
{
    public IReadOnlyCollection<string> Roles => ["Admin", "ClinicManager", "Doctor"];
}
