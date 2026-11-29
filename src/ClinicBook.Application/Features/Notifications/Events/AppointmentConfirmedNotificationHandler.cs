using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Events;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Events;

/// <summary>
/// Dispatches a notification when an appointment is confirmed.
/// </summary>
public sealed class AppointmentConfirmedNotificationHandler : INotificationHandler<AppointmentConfirmedEvent>
{
    private readonly IRepository<Patient> _patients;
    private readonly IUserContactService _userContactService;
    private readonly INotificationService _notificationService;

    /// <summary>Initializes the handler.</summary>
    public AppointmentConfirmedNotificationHandler(
        IRepository<Patient> patients,
        IUserContactService userContactService,
        INotificationService notificationService)
    {
        _patients = patients;
        _userContactService = userContactService;
        _notificationService = notificationService;
    }

    /// <inheritdoc />
    public async Task Handle(AppointmentConfirmedEvent notification, CancellationToken cancellationToken)
    {
        var userId = await ResolveUserIdAsync(notification.PatientId, cancellationToken).ConfigureAwait(false);
        var contact = await _userContactService.GetAsync(userId, cancellationToken).ConfigureAwait(false);

        await _notificationService.DispatchAsync(
            new NotificationDispatch(
                userId,
                "Appointment confirmed",
                $"Your appointment on {notification.StartUtc:u} has been confirmed.",
                Domain.Enums.NotificationChannel.InApp,
                contact?.Email,
                contact?.PhoneNumber,
                nameof(Appointment),
                notification.AppointmentId),
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<Guid> ResolveUserIdAsync(Guid patientId, CancellationToken cancellationToken)
    {
        var patient = await _patients.GetByIdAsync(patientId, cancellationToken).ConfigureAwait(false);
        return patient?.UserId ?? patientId;
    }
}
