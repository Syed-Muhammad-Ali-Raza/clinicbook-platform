using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using FluentAssertions;
using Xunit;

namespace ClinicBook.Domain.Tests;

public sealed class BookingStateMachineTests
{
    private static readonly DateTime Now = new(2026, 1, 2, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Appointment_ShouldFollow_HeldToConfirmedToCompleted()
    {
        var appointment = CreateAppointment();

        appointment.Status.Should().Be(AppointmentStatus.Held);

        appointment.MarkPendingPayment();
        appointment.Confirm(Now);
        appointment.Status.Should().Be(AppointmentStatus.Confirmed);
        appointment.ConfirmedAtUtc.Should().Be(Now);

        appointment.Complete();
        appointment.Status.Should().Be(AppointmentStatus.Completed);
    }

    [Fact]
    public void Appointment_ShouldReject_InvalidTransition()
    {
        var appointment = CreateAppointment();
        appointment.MarkPendingPayment();
        appointment.Confirm(Now);
        appointment.Complete();

        var act = () => appointment.Cancel("Too late", Now);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Completed*Cancelled*");
    }

    [Fact]
    public void Appointment_ShouldRecord_CancellationReason()
    {
        var appointment = CreateAppointment();

        appointment.Cancel("Patient request", Now);

        appointment.Status.Should().Be(AppointmentStatus.Cancelled);
        appointment.CancellationReason.Should().Be("Patient request");
        appointment.CancelledAtUtc.Should().Be(Now);
    }

    [Fact]
    public void SlotHold_ShouldRelease_AndRejectSecondTransition()
    {
        var hold = SlotHold.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Now,
            Now.AddMinutes(30),
            Now.AddMinutes(10));

        hold.IsActiveAt(Now.AddMinutes(9)).Should().BeTrue();
        hold.IsActiveAt(Now.AddMinutes(11)).Should().BeFalse();

        hold.Release();
        hold.Status.Should().Be(SlotHoldStatus.Released);

        var act = () => hold.Expire();
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Payment_ShouldTrack_PartialAndFullRefunds()
    {
        var payment = Payment.Create(Guid.NewGuid(), 10_000, "USD", "key-1");
        payment.MarkSucceeded("pi_123", Now);

        payment.RecordRefund(4_000);
        payment.Status.Should().Be(PaymentStatus.PartiallyRefunded);
        payment.RefundedMinor.Should().Be(4_000);

        payment.RecordRefund(6_000);
        payment.Status.Should().Be(PaymentStatus.Refunded);
        payment.RefundedMinor.Should().Be(10_000);
    }

    private static Appointment CreateAppointment()
        => Appointment.Hold(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Now.AddHours(1),
            Now.AddHours(1).AddMinutes(30),
            5_000,
            "USD",
            Now);
}
