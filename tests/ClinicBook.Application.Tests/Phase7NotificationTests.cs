using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Appointments.Commands.MarkNoShows;
using ClinicBook.Application.Features.Notifications.Commands.ProcessOutbox;
using ClinicBook.Application.Features.Reminders.Commands.SendAppointmentReminders;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ClinicBook.Application.Tests;

public sealed class Phase7NotificationTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Notification_ShouldTrackReadAndSentState()
    {
        var notification = Notification.Create(Guid.NewGuid(), NotificationChannel.InApp, "Title", "Body", "Appointment", Guid.NewGuid());

        notification.MarkSent(Now);
        notification.MarkRead(Now.AddMinutes(1));

        notification.Status.Should().Be(NotificationStatus.Sent);
        notification.SentAtUtc.Should().Be(Now);
        notification.ReadAtUtc.Should().Be(Now.AddMinutes(1));
    }

    [Fact]
    public void NotificationPreference_Update_ShouldApplyAllFlags()
    {
        var pref = NotificationPreference.Create(Guid.NewGuid());

        pref.Update(emailEnabled: false, smsEnabled: true, inAppEnabled: false, reminder24hEnabled: false, reminder2hEnabled: true);

        pref.EmailEnabled.Should().BeFalse();
        pref.SmsEnabled.Should().BeTrue();
        pref.InAppEnabled.Should().BeFalse();
        pref.Reminder24hEnabled.Should().BeFalse();
        pref.Reminder2hEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task ProcessOutbox_ShouldPublishPendingAndSkipProcessed()
    {
        var pending = OutboxMessage.Create("ClinicBook.Domain.Events.AppointmentConfirmedEvent, ClinicBook.Domain", "{}", Now.AddMinutes(-1));
        var processed = OutboxMessage.Create("ClinicBook.Domain.Events.AppointmentConfirmedEvent, ClinicBook.Domain", "{}", Now.AddMinutes(-2));
        processed.MarkProcessed(Now.AddMinutes(-1));

        var repo = new Mock<IRepository<OutboxMessage>>();
        repo.Setup(r => r.ListAsync(It.IsAny<ISpecification<OutboxMessage>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([pending]);

        var publisher = new Mock<IOutboxPublisher>();
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = new ProcessOutboxCommandHandler(
            repo.Object,
            publisher.Object,
            uow.Object,
            Mock.Of<IClock>(c => c.UtcNow == Now),
            Options.Create(new NotificationOptions { OutboxBatchSize = 100 }));

        var result = await handler.Handle(new ProcessOutboxCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        publisher.Verify(p => p.PublishAsync(pending, It.IsAny<CancellationToken>()), Times.Once);
        publisher.Verify(p => p.PublishAsync(processed, It.IsAny<CancellationToken>()), Times.Never);
        pending.Status.Should().Be(OutboxStatus.Processed);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendAppointmentReminders_ShouldSuppressDuplicateForSameAppointmentAndKind()
    {
        var appointment = Appointment.Hold(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Now.AddHours(24), Now.AddHours(24).AddMinutes(30), 0, "USD", Now);
        appointment.MarkPendingPayment();
        appointment.Confirm(Now);

        var appointments = new Mock<IRepository<Appointment>>();
        appointments.Setup(r => r.ListAsync(It.IsAny<ISpecification<Appointment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([appointment]);

        var reminders = new Mock<IRepository<Reminder>>();
        reminders.Setup(r => r.ListAsync(It.IsAny<ISpecification<Reminder>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Reminder.Schedule(appointment.Id, Guid.NewGuid(), ReminderKind.TwentyFourHours, Now.AddHours(24))]);

        var patient = Patient.Create(appointment.PatientId);
        var patients = Mock.Of<IRepository<Patient>>(r =>
            r.GetByIdAsync(appointment.PatientId, It.IsAny<CancellationToken>()) == Task.FromResult<Patient?>(patient));

        var prefs = new Mock<IRepository<NotificationPreference>>();
        prefs.Setup(r => r.ListAsync(It.IsAny<ISpecification<NotificationPreference>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var notificationService = new Mock<INotificationService>();
        var uow = new Mock<IUnitOfWork>();

        var handler = new SendAppointmentRemindersCommandHandler(
            appointments.Object,
            reminders.Object,
            patients,
            prefs.Object,
            Mock.Of<IUserContactService>(s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()) == Task.FromResult<UserContactDto?>(new UserContactDto(appointment.PatientId, "p@example.com", null))),
            notificationService.Object,
            uow.Object,
            Mock.Of<IClock>(c => c.UtcNow == Now),
            Options.Create(new ReminderOptions { WindowToleranceMinutes = 5 }));

        var result = await handler.Handle(new SendAppointmentRemindersCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        notificationService.Verify(s => s.DispatchAsync(It.IsAny<ClinicBook.Application.Features.Notifications.DTOs.NotificationDispatch>(), It.IsAny<CancellationToken>()), Times.Never);
        reminders.Verify(r => r.AddAsync(It.IsAny<Reminder>(), It.IsAny<CancellationToken>()), Times.Never);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MarkNoShows_ShouldMarkOverdueConfirmedAppointments()
    {
        var appointment = Appointment.Hold(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Now.AddHours(-2), Now.AddHours(-1), 0, "USD", Now.AddHours(-3));
        appointment.MarkPendingPayment();
        appointment.Confirm(Now.AddHours(-3));

        var repo = new Mock<IRepository<Appointment>>();
        repo.Setup(r => r.ListAsync(It.IsAny<ISpecification<Appointment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([appointment]);
        var uow = new Mock<IUnitOfWork>();
        uow.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = new MarkNoShowsCommandHandler(
            repo.Object,
            uow.Object,
            Mock.Of<IClock>(c => c.UtcNow == Now),
            Options.Create(new ReminderOptions { NoShowGraceMinutes = 15 }));

        var result = await handler.Handle(new MarkNoShowsCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        appointment.Status.Should().Be(AppointmentStatus.NoShow);
        uow.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task NotificationService_ShouldRespectPreferenceSuppression()
    {
        // This is a behavior contract test at application boundary: preference disabled means no dispatch.
        // We test via SendAppointmentReminders which checks preference flags.
        var appointment = Appointment.Hold(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Now.AddHours(2), Now.AddHours(2).AddMinutes(30), 0, "USD", Now);
        appointment.MarkPendingPayment();
        appointment.Confirm(Now);

        var appointments = new Mock<IRepository<Appointment>>();
        appointments.Setup(r => r.ListAsync(It.IsAny<ISpecification<Appointment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([appointment]);

        var reminders = new Mock<IRepository<Reminder>>();
        reminders.Setup(r => r.ListAsync(It.IsAny<ISpecification<Reminder>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var prefs = new Mock<IRepository<NotificationPreference>>();
        var disabled = NotificationPreference.Create(appointment.PatientId);
        disabled.Update(true, false, true, false, false); // reminder windows disabled
        prefs.Setup(r => r.ListAsync(It.IsAny<ISpecification<NotificationPreference>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([disabled]);

        var notificationService = new Mock<INotificationService>();
        var patient = Patient.Create(appointment.PatientId);
        var handler = new SendAppointmentRemindersCommandHandler(
            appointments.Object,
            reminders.Object,
            Mock.Of<IRepository<Patient>>(r => r.GetByIdAsync(appointment.PatientId, It.IsAny<CancellationToken>()) == Task.FromResult<Patient?>(patient)),
            prefs.Object,
            Mock.Of<IUserContactService>(s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()) == Task.FromResult<UserContactDto?>(new UserContactDto(appointment.PatientId, "p@example.com", null))),
            notificationService.Object,
            Mock.Of<IUnitOfWork>(),
            Mock.Of<IClock>(c => c.UtcNow == Now),
            Options.Create(new ReminderOptions { WindowToleranceMinutes = 5 }));

        var result = await handler.Handle(new SendAppointmentRemindersCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        notificationService.Verify(s => s.DispatchAsync(It.IsAny<ClinicBook.Application.Features.Notifications.DTOs.NotificationDispatch>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
