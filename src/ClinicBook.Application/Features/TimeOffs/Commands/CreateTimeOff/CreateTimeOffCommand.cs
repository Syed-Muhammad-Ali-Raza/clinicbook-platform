using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.TimeOffs.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.TimeOffs.Commands.CreateTimeOff;

public sealed record CreateTimeOffCommand(Guid ProviderId, DateTime StartUtc, DateTime EndUtc, string? Reason)
    : IRequest<Result<TimeOffDto>>, IAuthorizedRequest, ITransactionalCommand
{
    public IReadOnlyCollection<string> Roles => ["Admin", "ClinicManager", "Doctor"];
}
