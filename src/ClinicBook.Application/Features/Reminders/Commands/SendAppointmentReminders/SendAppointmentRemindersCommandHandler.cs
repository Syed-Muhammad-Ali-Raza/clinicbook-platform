using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Notifications;
using ClinicBook.Application.Features.Notifications.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Reminders.Commands.SendAppointmentReminders;

/// <summary>
/// Sends idempotent appointment reminders for 24-hour and 2-hour windows.
/// </summary>
public sealed class SendAppointmentRemindersCommandHandler : IRequestHandler<SendAppointmentRemindersCommand, Result>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Reminder> _reminders;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<NotificationPreference> _preferences;
    private readonly IUserContactService _userContactService;
    private readonly INotificationService _notificationService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ReminderOptions _options;

    /// <summary>Initializes the handler.</summary>
    public SendAppointmentRemindersCommandHandler(
        IRepository<Appointment> appointments,
        IRepository<Reminder> reminders,
        IRepository<Patient> patients,
        IRepository<NotificationPreference> preferences,
        IUserContactService userContactService,
        INotificationService notificationService,
        IUnitOfWork unitOfWork,
        IClock clock,
        IOptions<ReminderOptions> options)
    {
        _appointments = appointments;
        _reminders = reminders;
        _patients = patients;
        _preferences = preferences;
        _userContactService = userContactService;
        _notificationService = notificationService;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _options = options.Value;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(SendAppointmentRemindersCommand request, CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            return Result.Success();
        }

        var nowUtc = NormalizeUtc(_clock.UtcNow);
        var tolerance = TimeSpan.FromMinutes(Math.Max(1, _options.WindowToleranceMinutes));
        var windows = new[]
        {
            (Kind: ReminderKind.TwentyFourHours, Offset: TimeSpan.FromHours(24)),
            (Kind: ReminderKind.TwoHours, Offset: TimeSpan.FromHours(2))
        };

        var changed = false;
        foreach (var window in windows)
        {
            var windowCenter = nowUtc.Add(window.Offset);
            var startUtc = windowCenter.Subtract(tolerance);
            var endUtc = windowCenter.Add(tolerance);
            var appointments = await _appointments.ListAsync(
                new ConfirmedAppointmentsInWindow(startUtc, endUtc),
                cancellationToken).ConfigureAwait(false);

            foreach (var appointment in appointments)
            {
                var existing = await _reminders.ListAsync(
                    new NotificationSpecifications.RemindersForAppointmentAndKind(appointment.Id, window.Kind),
                    cancellationToken).ConfigureAwait(false);
                if (existing.Count > 0)
                {
                    continue;
                }

                var patient = await _patients.GetByIdAsync(appointment.PatientId, cancellationToken).ConfigureAwait(false);
                var userId = patient?.UserId ?? appointment.PatientId;
                var preferences = await GetOrDefaultPreferencesAsync(userId, cancellationToken).ConfigureAwait(false);
                if (!IsReminderEnabled(preferences, window.Kind))
                {
                    continue;
                }

                var contact = await _userContactService.GetAsync(userId, cancellationToken).ConfigureAwait(false);
                var reminder = Reminder.Schedule(appointment.Id, userId, window.Kind, windowCenter);
                await _reminders.AddAsync(reminder, cancellationToken).ConfigureAwait(false);

                var title = window.Kind == ReminderKind.TwentyFourHours
                    ? "Appointment reminder: 24 hours"
                    : "Appointment reminder: 2 hours";
                var message = $"Reminder: your appointment starts at {appointment.StartUtc:u}.";
                await _notificationService.DispatchAsync(
                    new NotificationDispatch(
                        userId,
                        title,
                        message,
                        NotificationChannel.InApp,
                        contact?.Email,
                        contact?.PhoneNumber,
                        nameof(Appointment),
                        appointment.Id),
                    cancellationToken).ConfigureAwait(false);

                reminder.MarkSent(NormalizeUtc(_clock.UtcNow));
                changed = true;
            }
        }

        if (changed)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        return Result.Success();
    }

    private async Task<NotificationPreference> GetOrDefaultPreferencesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var existing = await _preferences.ListAsync(
            new NotificationSpecifications.PreferencesForUser(userId),
            cancellationToken).ConfigureAwait(false);
        return existing.Count > 0 ? existing[0] : NotificationPreference.Create(userId);
    }

    private static bool IsReminderEnabled(NotificationPreference preference, ReminderKind kind)
        => kind == ReminderKind.TwentyFourHours ? preference.Reminder24hEnabled : preference.Reminder2hEnabled;

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };

    private sealed class ConfirmedAppointmentsInWindow : Specification<Appointment>
    {
        public ConfirmedAppointmentsInWindow(DateTime startUtc, DateTime endUtc)
        {
            Criteria = a => a.Status == AppointmentStatus.Confirmed &&
                            a.StartUtc >= startUtc &&
                            a.StartUtc <= endUtc &&
                            !a.IsDeleted;
            EnableTracking();
        }
    }
}
