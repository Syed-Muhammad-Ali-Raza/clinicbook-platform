using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Application.Features.TimeOffs.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.TimeOffs.Commands.CreateTimeOff;

public sealed class CreateTimeOffCommandHandler : IRequestHandler<CreateTimeOffCommand, Result<TimeOffDto>>
{
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<TimeOff> _timeOffs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISlotCacheInvalidator _cacheInvalidator;

    public CreateTimeOffCommandHandler(
        IRepository<Provider> providers,
        IRepository<TimeOff> timeOffs,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        ISlotCacheInvalidator cacheInvalidator)
    {
        _providers = providers;
        _timeOffs = timeOffs;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _cacheInvalidator = cacheInvalidator;
    }

    public async Task<Result<TimeOffDto>> Handle(CreateTimeOffCommand request, CancellationToken cancellationToken)
    {
        var provider = await _providers.GetByIdAsync(request.ProviderId, cancellationToken).ConfigureAwait(false);
        if (provider is null)
        {
            return Result<TimeOffDto>.Failure(new Error("Provider.NotFound", "Provider was not found.", ErrorType.NotFound));
        }

        if (_currentUser.Roles.Contains("Doctor", StringComparer.OrdinalIgnoreCase) &&
            !_currentUser.Roles.Contains("Admin", StringComparer.OrdinalIgnoreCase) &&
            !_currentUser.Roles.Contains("ClinicManager", StringComparer.OrdinalIgnoreCase))
        {
            if (!provider.UserId.HasValue || provider.UserId != _currentUser.UserId)
            {
                return Result<TimeOffDto>.Failure(new Error("TimeOff.Forbidden", "You can only manage your own time off.", ErrorType.Forbidden));
            }
        }

        var entity = new TimeOff
        {
            ProviderId = request.ProviderId,
            StartUtc = DateTime.SpecifyKind(request.StartUtc, DateTimeKind.Utc),
            EndUtc = DateTime.SpecifyKind(request.EndUtc, DateTimeKind.Utc),
            Reason = request.Reason?.Trim()
        };
        await _timeOffs.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _cacheInvalidator.InvalidateProviderAsync(request.ProviderId, cancellationToken: cancellationToken).ConfigureAwait(false);
        return Result<TimeOffDto>.Success(new TimeOffDto(entity.Id, entity.ProviderId, entity.StartUtc, entity.EndUtc, entity.Reason));
    }
}
