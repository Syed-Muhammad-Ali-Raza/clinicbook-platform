using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Events;
using MediatR;

namespace ClinicBook.Application.Features.Notifications.Events;

/// <summary>
/// Dispatches a notification when an appointment is cancelled.
/// </summary>
public sealed class AppointmentCancelledNotificationHandler : INotificationHandler<AppointmentCancelledEvent>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Patient> _patients;
    private readonly IUserContactService _userContactService;
    private readonly INotificationService _notificationService;

    /// <summary>Initializes the handler.</summary>
    public AppointmentCancelledNotificationHandler(
        IRepository<Appointment> appointments,
        IRepository<Patient> patients,
        IUserContactService userContactService,
        INotificationService notificationService)
    {
        _appointments = appointments;
        _patients = patients;
        _userContactService = userContactService;
        _notificationService = notificationService;
    }

    /// <inheritdoc />
    public async Task Handle(AppointmentCancelledEvent notification, CancellationToken cancellationToken)
    {
        var appointment = await _appointments.GetByIdAsync(notification.AppointmentId, cancellationToken).ConfigureAwait(false);
        if (appointment is null)
        {
            return;
        }

        var patient = await _patients.GetByIdAsync(appointment.PatientId, cancellationToken).ConfigureAwait(false);
        var userId = patient?.UserId ?? appointment.PatientId;
        var contact = await _userContactService.GetAsync(userId, cancellationToken).ConfigureAwait(false);

        await _notificationService.DispatchAsync(
            new NotificationDispatch(
                userId,
                "Appointment cancelled",
                $"Your appointment was cancelled. Reason: {notification.Reason}",
                Domain.Enums.NotificationChannel.InApp,
                contact?.Email,
                contact?.PhoneNumber,
                nameof(Appointment),
                notification.AppointmentId),
            cancellationToken).ConfigureAwait(false);
    }
}
