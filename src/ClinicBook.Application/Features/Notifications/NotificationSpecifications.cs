using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Application.Features.Notifications;

/// <summary>Reusable specifications for notification and reminder queries.</summary>
public static class NotificationSpecifications
{
    /// <summary>Notifications belonging to a user, newest first.</summary>
    public sealed class NotificationsForUser : Specification<Notification>
    {
        /// <summary>Initializes the specification.</summary>
        public NotificationsForUser(Guid userId)
        {
            Criteria = n => n.UserId == userId && !n.IsDeleted;
            ApplyOrderByDescending(n => n.CreatedAtUtc);
        }
    }

    /// <summary>Unprocessed pending outbox messages ordered by occurrence time.</summary>
    public sealed class UnprocessedOutbox : Specification<OutboxMessage>
    {
        /// <summary>Initializes the specification.</summary>
        public UnprocessedOutbox(int limit, DateTime nowUtc)
        {
            _ = nowUtc;
            Criteria = m => m.Status == OutboxStatus.Pending && m.ProcessedAtUtc == null;
            ApplyOrderBy(m => m.OccurredOnUtc);
            ApplyPaging(0, limit);
            EnableTracking();
        }
    }

    /// <summary>Notification preferences for a user.</summary>
    public sealed class PreferencesForUser : Specification<NotificationPreference>
    {
        /// <summary>Initializes the specification.</summary>
        public PreferencesForUser(Guid userId)
        {
            Criteria = p => p.UserId == userId && !p.IsDeleted;
            EnableTracking();
        }
    }

    /// <summary>Reminder for an appointment and kind.</summary>
    public sealed class RemindersForAppointmentAndKind : Specification<Reminder>
    {
        /// <summary>Initializes the specification.</summary>
        public RemindersForAppointmentAndKind(Guid appointmentId, ReminderKind kind)
        {
            Criteria = r => r.AppointmentId == appointmentId && r.Kind == kind && !r.IsDeleted;
            EnableTracking();
        }
    }

    /// <summary>Pending reminders scheduled at or before a cutoff.</summary>
    public sealed class RemindersPending : Specification<Reminder>
    {
        /// <summary>Initializes the specification.</summary>
        public RemindersPending(DateTime cutoffUtc)
        {
            Criteria = r => r.Status == ReminderStatus.Scheduled &&
                            r.ScheduledForUtc <= cutoffUtc &&
                            !r.IsDeleted;
            ApplyOrderBy(r => r.ScheduledForUtc);
            EnableTracking();
        }
    }
}
