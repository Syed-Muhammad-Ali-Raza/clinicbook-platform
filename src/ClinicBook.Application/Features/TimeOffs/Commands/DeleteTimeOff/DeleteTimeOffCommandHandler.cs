using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.TimeOffs.Commands.DeleteTimeOff;

public sealed class DeleteTimeOffCommandHandler : IRequestHandler<DeleteTimeOffCommand, Result>
{
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<TimeOff> _timeOffs;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISlotCacheInvalidator _cacheInvalidator;

    public DeleteTimeOffCommandHandler(
        IRepository<Provider> providers,
        IRepository<TimeOff> timeOffs,
        ICurrentUser currentUser,
        IUnitOfWork unitOfWork,
        ISlotCacheInvalidator cacheInvalidator)
    {
        _providers = providers; _timeOffs = timeOffs; _currentUser = currentUser; _unitOfWork = unitOfWork; _cacheInvalidator = cacheInvalidator;
    }

    public async Task<Result> Handle(DeleteTimeOffCommand request, CancellationToken cancellationToken)
    {
        var provider = await _providers.GetByIdAsync(request.ProviderId, cancellationToken).ConfigureAwait(false);
        if (provider is null)
        {
            return Result.Failure(new Error("Provider.NotFound", "Provider was not found.", ErrorType.NotFound));
        }

        if (_currentUser.Roles.Contains("Doctor", StringComparer.OrdinalIgnoreCase) &&
            !_currentUser.Roles.Contains("Admin", StringComparer.OrdinalIgnoreCase) &&
            !_currentUser.Roles.Contains("ClinicManager", StringComparer.OrdinalIgnoreCase) &&
            (!provider.UserId.HasValue || provider.UserId != _currentUser.UserId))
        {
            return Result.Failure(new Error("TimeOff.Forbidden", "You can only manage your own time off.", ErrorType.Forbidden));
        }

        var timeOff = await _timeOffs.GetByIdAsync(request.TimeOffId, cancellationToken).ConfigureAwait(false);
        if (timeOff is null || timeOff.ProviderId != request.ProviderId)
        {
            return Result.Failure(new Error("TimeOff.NotFound", "Time off entry was not found.", ErrorType.NotFound));
        }

        _timeOffs.Remove(timeOff);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _cacheInvalidator.InvalidateProviderAsync(request.ProviderId, cancellationToken: cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }
}
