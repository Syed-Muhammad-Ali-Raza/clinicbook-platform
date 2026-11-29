using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Commands.UpdateNotificationPreferences;

/// <summary>
/// Creates or updates the current user's notification preferences.
/// </summary>
public sealed class UpdateNotificationPreferencesCommandHandler
    : IRequestHandler<UpdateNotificationPreferencesCommand, Result<NotificationPreferenceDto>>
{
    private readonly IRepository<NotificationPreference> _preferences;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    /// <summary>Initializes the handler.</summary>
    public UpdateNotificationPreferencesCommandHandler(
        IRepository<NotificationPreference> preferences,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _preferences = preferences;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    /// <inheritdoc />
    public async Task<Result<NotificationPreferenceDto>> Handle(
        UpdateNotificationPreferencesCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.UserId.HasValue)
        {
            return Result<NotificationPreferenceDto>.Failure(
                new Error("Notification.Unauthenticated", "Authentication is required.", ErrorType.Unauthorized));
        }

        var userId = _currentUser.UserId.Value;
        var existing = await _preferences.ListAsync(
            new NotificationSpecifications.PreferencesForUser(userId),
            cancellationToken).ConfigureAwait(false);
        var preference = existing.Count > 0 ? existing[0] : null;
        if (preference is null)
        {
            preference = NotificationPreference.Create(userId);
            preference.Update(
                request.EmailEnabled,
                request.SmsEnabled,
                request.InAppEnabled,
                request.Reminder24hEnabled,
                request.Reminder2hEnabled);
            await _preferences.AddAsync(preference, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            preference.Update(
                request.EmailEnabled,
                request.SmsEnabled,
                request.InAppEnabled,
                request.Reminder24hEnabled,
                request.Reminder2hEnabled);
            _preferences.Update(preference);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return Result<NotificationPreferenceDto>.Success(NotificationMapper.ToDto(preference));
    }
}
