using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Appointments;
using ClinicBook.Application.Features.Appointments.Commands.HoldAppointment;
using ClinicBook.Application.Features.Payments.Commands.ProcessPaymentWebhook;
using ClinicBook.Application.Features.Payments.Commands.RefundPayment;
using ClinicBook.Application.Features.Payments.DTOs;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Application.Features.Schedules.DTOs;
using ClinicBook.Application.Features.Schedules.Queries.GetProviderSlotsRaw;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ClinicBook.Application.Tests;

public sealed class Phase5BookingTests
{
    private static readonly DateTime Now = new(2026, 2, 2, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void BookingPolicy_ShouldTaperRefundBetweenNoticeThresholds()
    {
        var options = new SlotEngineOptions
        {
            FullRefundNoticeMinutes = 1440,
            NoRefundNoticeMinutes = 120
        };
        var fullRefundStart = Now.AddMinutes(2_000);

        BookingPolicy.CalculateRefundMinor(10_000, fullRefundStart, Now, options).Should().Be(10_000);
        BookingPolicy.CalculateRefundMinor(10_000, Now.AddMinutes(120), Now, options).Should().Be(0);
        BookingPolicy.CalculateRefundMinor(10_000, Now.AddMinutes(780), Now, options).Should().Be(5_000);
    }

    [Fact]
    public async Task HoldAppointment_ShouldReturnConflict_WhenAnotherHoldExists()
    {
        var clinic = new Clinic { Name = "Clinic", TimeZone = "UTC" };
        var provider = new Provider { ClinicId = clinic.Id, DisplayName = "Dr. A" };
        var service = new Service
        {
            ClinicId = clinic.Id,
            ProviderId = provider.Id,
            Name = "Visit",
            DurationMinutes = 30,
            PriceMinor = 5_000,
            CurrencyCode = "USD"
        };
        var start = Now.AddDays(1);

        var providers = Mock.Of<IRepository<Provider>>(r =>
            r.GetByIdAsync(provider.Id, It.IsAny<CancellationToken>()) == Task.FromResult<Provider?>(provider));
        var clinics = Mock.Of<IRepository<Clinic>>(r =>
            r.GetByIdAsync(clinic.Id, It.IsAny<CancellationToken>()) == Task.FromResult<Clinic?>(clinic));
        var services = Mock.Of<IRepository<Service>>(r =>
            r.GetByIdAsync(service.Id, It.IsAny<CancellationToken>()) == Task.FromResult<Service?>(service));
        var patients = new Mock<IRepository<Patient>>();
        patients.Setup(r => r.ListAsync(It.IsAny<ISpecification<Patient>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Patient.Create(Guid.NewGuid())]);

        var competingHold = SlotHold.Create(Guid.NewGuid(), provider.Id, start, start.AddMinutes(30), Now.AddMinutes(10));
        var holds = new Mock<IRepository<SlotHold>>();
        holds.Setup(r => r.ListAsync(It.IsAny<ISpecification<SlotHold>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([competingHold]);

        var appointments = new Mock<IRepository<Appointment>>();
        appointments.Setup(r => r.ListAsync(It.IsAny<ISpecification<Appointment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        var unitOfWork = Mock.Of<IUnitOfWork>();
        var currentUser = Mock.Of<ICurrentUser>(u => u.UserId == Guid.NewGuid() && u.IsAuthenticated);
        var clock = Mock.Of<IClock>(c => c.UtcNow == Now);

        var availability = Result<ProviderSlotsData>.Success(new ProviderSlotsData(
            provider.Id,
            DateOnly.FromDateTime(start),
            service.Id,
            "UTC",
            [new RawSlotDto(start, start.AddMinutes(30), start, start.AddMinutes(30))]));
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetProviderSlotsRawQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(availability);

        var slotLock = new Mock<ISlotLock>();
        slotLock.Setup(s => s.AcquireAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<IDisposable>());

        var handler = new HoldAppointmentCommandHandler(
            providers,
            clinics,
            services,
            patients.Object,
            appointments.Object,
            holds.Object,
            unitOfWork,
            currentUser,
            clock,
            sender.Object,
            slotLock.Object,
            Mock.Of<ISlotCacheInvalidator>(),
            Options.Create(new SlotEngineOptions()));

        var result = await handler.Handle(
            new HoldAppointmentCommand(provider.Id, service.Id, start),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Slot.Unavailable");
        result.Error.Type.Should().Be(ErrorType.Conflict);
    }

    [Fact]
    public async Task ProcessPaymentWebhook_ShouldSkip_DuplicateEvent()
    {
        var gateway = new StubPaymentGateway(new PaymentWebhookResult(
            "evt_1",
            "checkout.session.completed",
            "cs_1",
            "pi_1",
            true,
            null));
        var events = new Mock<IRepository<PaymentWebhookEvent>>();
        events.Setup(r => r.ListAsync(It.IsAny<ISpecification<PaymentWebhookEvent>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([PaymentWebhookEvent.Create("evt_1", "checkout.session.completed", Now)]);
        var unitOfWork = new Mock<IUnitOfWork>();

        var handler = new ProcessPaymentWebhookCommandHandler(
            events.Object,
            Mock.Of<IRepository<Payment>>(),
            Mock.Of<IRepository<Refund>>(),
            Mock.Of<IRepository<Appointment>>(),
            gateway,
            unitOfWork.Object,
            Mock.Of<IClock>(c => c.UtcNow == Now),
            Mock.Of<ISlotCacheInvalidator>());

        var result = await handler.Handle(
            new ProcessPaymentWebhookCommand("{}", "sig"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Duplicate.Should().BeTrue();
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ProcessPaymentWebhook_ShouldRefund_LateSuccessForExpiredAppointment()
    {
        var payment = Payment.Create(Guid.NewGuid(), 5_000, "USD", "idem-1");
        payment.AttachCheckoutSession("cs_1", "https://checkout.example/cs_1");

        var appointment = Appointment.Hold(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Now.AddHours(2), Now.AddHours(2).AddMinutes(30), 5_000, "USD", Now);
        appointment.Expire(Now);

        var gateway = new StubPaymentGateway(new PaymentWebhookResult(
            "evt_2",
            "checkout.session.completed",
            "cs_1",
            "pi_1",
            true,
            null));
        var events = new Mock<IRepository<PaymentWebhookEvent>>();
        events.Setup(r => r.ListAsync(It.IsAny<ISpecification<PaymentWebhookEvent>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        events.Setup(r => r.AddAsync(It.IsAny<PaymentWebhookEvent>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((PaymentWebhookEvent e, CancellationToken _) => e);

        var payments = new Mock<IRepository<Payment>>();
        payments.Setup(r => r.ListAsync(It.IsAny<ISpecification<Payment>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([payment]);

        var appointments = Mock.Of<IRepository<Appointment>>(r =>
            r.GetByIdAsync(payment.AppointmentId, It.IsAny<CancellationToken>()) == Task.FromResult<Appointment?>(appointment));

        var refunds = new Mock<IRepository<Refund>>();
        refunds.Setup(r => r.AddAsync(It.IsAny<Refund>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Refund r, CancellationToken _) => r);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = new ProcessPaymentWebhookCommandHandler(
            events.Object,
            payments.Object,
            refunds.Object,
            appointments,
            gateway,
            unitOfWork.Object,
            Mock.Of<IClock>(c => c.UtcNow == Now),
            Mock.Of<ISlotCacheInvalidator>());

        var result = await handler.Handle(
            new ProcessPaymentWebhookCommand("{}", "sig"),
            CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value!.Duplicate.Should().BeFalse();
        payment.Status.Should().Be(PaymentStatus.Refunded);
        payment.RefundedMinor.Should().Be(5_000);
        refunds.Verify(r => r.AddAsync(It.IsAny<Refund>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefundPayment_ShouldForbid_NonStaffUser()
    {
        var payment = Payment.Create(Guid.NewGuid(), 5_000, "USD", "idem-refund");
        payment.MarkSucceeded("pi_1", Now);
        var appointment = Appointment.Hold(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            Now.AddHours(2), Now.AddHours(2).AddMinutes(30), 5_000, "USD", Now);

        var payments = Mock.Of<IRepository<Payment>>(r =>
            r.GetByIdAsync(payment.Id, It.IsAny<CancellationToken>()) == Task.FromResult<Payment?>(payment));
        var appointments = Mock.Of<IRepository<Appointment>>(r =>
            r.GetByIdAsync(payment.AppointmentId, It.IsAny<CancellationToken>()) == Task.FromResult<Appointment?>(appointment));
        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(u => u.IsAuthenticated).Returns(true);
        currentUser.Setup(u => u.Roles).Returns([]);

        var gateway = new Mock<IPaymentGateway>();
        var handler = new RefundPaymentCommandHandler(
            payments,
            Mock.Of<IRepository<Refund>>(),
            appointments,
            Mock.Of<IUnitOfWork>(),
            currentUser.Object,
            gateway.Object);

        var result = await handler.Handle(
            new RefundPaymentCommand(payment.Id, null, "Administrative refund"),
            CancellationToken.None);

        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Payment.Forbidden");
        result.Error.Type.Should().Be(ErrorType.Forbidden);
        gateway.Verify(
            g => g.RefundAsync(It.IsAny<RefundRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private sealed class StubPaymentGateway(PaymentWebhookResult webhook) : IPaymentGateway
    {
        public Task<CheckoutSessionResult> CreateCheckoutSessionAsync(
            CheckoutSessionRequest request,
            CancellationToken cancellationToken)
            => Task.FromResult(new CheckoutSessionResult("cs_1", "https://checkout.example/cs_1"));

        public PaymentWebhookResult VerifyWebhook(string payload, string signature) => webhook;

        public Task<RefundResult> RefundAsync(RefundRequest request, CancellationToken cancellationToken)
            => Task.FromResult(new RefundResult("re_1", true, null));
    }
}
