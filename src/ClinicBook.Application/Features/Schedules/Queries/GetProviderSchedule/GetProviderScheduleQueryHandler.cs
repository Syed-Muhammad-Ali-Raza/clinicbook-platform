using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Schedules.Queries.GetProviderSchedule;

public sealed class GetProviderScheduleQueryHandler : IRequestHandler<GetProviderScheduleQuery, Result<ProviderScheduleDto>>
{
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<WorkingSchedule> _schedules;

    public GetProviderScheduleQueryHandler(IRepository<Provider> providers, IRepository<WorkingSchedule> schedules)
    {
        _providers = providers;
        _schedules = schedules;
    }

    public async Task<Result<ProviderScheduleDto>> Handle(GetProviderScheduleQuery request, CancellationToken cancellationToken)
    {
        var provider = await _providers.GetByIdAsync(request.ProviderId, cancellationToken).ConfigureAwait(false);
        if (provider is null)
        {
            return Result<ProviderScheduleDto>.Failure(new Error("Provider.NotFound", "Provider was not found.", ErrorType.NotFound));
        }

        var schedules = await _schedules.ListAsync(new Spec(request.ProviderId), cancellationToken).ConfigureAwait(false);
        var days = schedules.Select(s => new WorkingScheduleDto(
            s.Id, s.DayOfWeek, s.StartTime, s.EndTime, s.IsActive,
            s.Breaks.OrderBy(b => b.StartTime).Select(b => new ScheduleBreakDto(b.Id, b.StartTime, b.EndTime, b.Label)).ToList()
        )).ToList();

        return Result<ProviderScheduleDto>.Success(new ProviderScheduleDto(request.ProviderId, days));
    }

    private sealed class Spec : Specification<WorkingSchedule>
    {
        public Spec(Guid providerId)
        {
            Criteria = s => s.ProviderId == providerId;
            AddInclude(s => s.Breaks);
            ApplyOrderBy(s => s.DayOfWeek);
        }
    }
}
