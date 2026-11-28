using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Schedules.Commands.UpsertProviderSchedule;

public sealed record UpsertProviderScheduleCommand(Guid ProviderId, IReadOnlyList<UpsertScheduleDayRequest> Days)
    : IRequest<Result<ProviderScheduleDto>>, IAuthorizedRequest, ITransactionalCommand
{
    public IReadOnlyCollection<string> Roles => ["Admin", "ClinicManager", "Doctor"];
}
