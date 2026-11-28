using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Schedules.Commands.UpsertProviderSchedule;

public sealed class UpsertProviderScheduleCommandHandler : IRequestHandler<UpsertProviderScheduleCommand, Result<ProviderScheduleDto>>
{
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<WorkingSchedule> _schedules;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISlotCacheInvalidator _cacheInvalidator;

    public UpsertProviderScheduleCommandHandler(
        IRepository<Provider> providers,
        IRepository<WorkingSchedule> schedules,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        ISlotCacheInvalidator cacheInvalidator)
    {
        _providers = providers;
        _schedules = schedules;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task<Result<ProviderScheduleDto>> Handle(UpsertProviderScheduleCommand request, CancellationToken cancellationToken)
    {
        var provider = await _providers.GetByIdAsync(request.ProviderId, cancellationToken).ConfigureAwait(false);
        if (provider is null)
        {
            return Result<ProviderScheduleDto>.Failure(new Error("Provider.NotFound", "Provider was not found.", ErrorType.NotFound));
        }

        if (_currentUser.Roles.Contains("Doctor", StringComparer.OrdinalIgnoreCase) &&
            !_currentUser.Roles.Contains("Admin", StringComparer.OrdinalIgnoreCase) &&
            !_currentUser.Roles.Contains("ClinicManager", StringComparer.OrdinalIgnoreCase))
        {
            if (!provider.UserId.HasValue || provider.UserId != _currentUser.UserId)
            {
                return Result<ProviderScheduleDto>.Failure(new Error("Schedule.Forbidden", "You can only manage your own schedule.", ErrorType.Forbidden));
            }
        }

        foreach (var day in request.Days)
        {
            var breaks = day.Breaks ?? [];
            foreach (var b in breaks)
            {
                if (b.StartTime < day.StartTime || b.EndTime > day.EndTime)
                {
                    return Result<ProviderScheduleDto>.Failure(new Error("Schedule.InvalidBreak", "Break must be within the schedule window.", ErrorType.Validation));
                }
            }
            var ordered = breaks.OrderBy(b => b.StartTime).ToList();
            for (var i = 1; i < ordered.Count; i++)
            {
                if (ordered[i].StartTime < ordered[i - 1].EndTime)
                {
                    return Result<ProviderScheduleDto>.Failure(new Error("Schedule.OverlappingBreaks", "Breaks must not overlap.", ErrorType.Validation));
                }
            }
        }

        var existing = await _schedules.ListAsync(new ExistingSpec(request.ProviderId), cancellationToken).ConfigureAwait(false);
        foreach (var s in existing)
        {
            _schedules.Remove(s);
        }

        var created = new List<WorkingSchedule>();
        foreach (var day in request.Days.OrderBy(d => d.DayOfWeek).ThenBy(d => d.StartTime))
        {
            var schedule = new WorkingSchedule
            {
                ProviderId = request.ProviderId,
                DayOfWeek = day.DayOfWeek,
                StartTime = day.StartTime,
                EndTime = day.EndTime,
                IsActive = day.IsActive
            };
            foreach (var b in (day.Breaks ?? []).OrderBy(x => x.StartTime))
            {
                schedule.Breaks.Add(new ScheduleBreak { StartTime = b.StartTime, EndTime = b.EndTime, Label = b.Label?.Trim() });
            }
            await _schedules.AddAsync(schedule, cancellationToken).ConfigureAwait(false);
            created.Add(schedule);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _cacheInvalidator.InvalidateProviderAsync(request.ProviderId, cancellationToken: cancellationToken).ConfigureAwait(false);

        var dtoDays = created.Select(s => new WorkingScheduleDto(
            s.Id, s.DayOfWeek, s.StartTime, s.EndTime, s.IsActive,
            s.Breaks.OrderBy(b => b.StartTime).Select(b => new ScheduleBreakDto(b.Id, b.StartTime, b.EndTime, b.Label)).ToList())).ToList();
        return Result<ProviderScheduleDto>.Success(new ProviderScheduleDto(request.ProviderId, dtoDays));
    }

    private sealed class ExistingSpec : Specification<WorkingSchedule>
    {
        public ExistingSpec(Guid providerId)
        {
            Criteria = s => s.ProviderId == providerId;
            AddInclude(s => s.Breaks);
        }
    }
}
