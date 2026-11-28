using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Payments.DTOs;
using ClinicBook.Application.Features.Schedules;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using MediatR;

namespace ClinicBook.Application.Features.Payments.Commands.ProcessPaymentWebhook;

/// <summary>
/// Processes Stripe webhooks with provider-event idempotency and late-payment refunds.
/// </summary>
public sealed class ProcessPaymentWebhookCommandHandler : IRequestHandler<ProcessPaymentWebhookCommand, Result<WebhookResultDto>>
{
    private readonly IRepository<PaymentWebhookEvent> _events;
    private readonly IRepository<Payment> _payments;
    private readonly IRepository<Refund> _refunds;
    private readonly IRepository<Appointment> _appointments;
    private readonly IPaymentGateway _gateway;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly ISlotCacheInvalidator _cacheInvalidator;

    /// <summary>Initializes the handler.</summary>
    public ProcessPaymentWebhookCommandHandler(
        IRepository<PaymentWebhookEvent> events,
        IRepository<Payment> payments,
        IRepository<Refund> refunds,
        IRepository<Appointment> appointments,
        IPaymentGateway gateway,
        IUnitOfWork unitOfWork,
        IClock clock,
        ISlotCacheInvalidator cacheInvalidator)
    {
        _events = events;
        _payments = payments;
        _refunds = refunds;
        _appointments = appointments;
        _gateway = gateway;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _cacheInvalidator = cacheInvalidator;
    }

    /// <inheritdoc />
    public async Task<Result<WebhookResultDto>> Handle(ProcessPaymentWebhookCommand request, CancellationToken cancellationToken)
    {
        PaymentWebhookResult parsed;
        try
        {
            parsed = _gateway.VerifyWebhook(request.Payload, request.Signature);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Failure("Payment.InvalidSignature", "Webhook signature verification failed.", ErrorType.Validation);
        }

        if (string.IsNullOrWhiteSpace(parsed.EventId))
        {
            return Failure("Payment.InvalidWebhook", "Webhook event id is missing.", ErrorType.Validation);
        }

        var processed = await _events.ListAsync(
            new PaymentSpecifications.WebhookEventById(parsed.EventId),
            cancellationToken).ConfigureAwait(false);
        if (processed.Count > 0)
        {
            return Result<WebhookResultDto>.Success(new WebhookResultDto(true, true));
        }

        var nowUtc = _clock.UtcNow.Kind == DateTimeKind.Utc
            ? _clock.UtcNow
            : DateTime.SpecifyKind(_clock.UtcNow, DateTimeKind.Utc);

        Payment? payment = null;
        if (!string.IsNullOrWhiteSpace(parsed.CheckoutSessionId))
        {
            var bySession = await _payments.ListAsync(
                new PaymentSpecifications.ByCheckoutSession(parsed.CheckoutSessionId),
                cancellationToken).ConfigureAwait(false);
            payment = bySession.Count > 0 ? bySession[0] : null;
        }

        if (payment is null && !string.IsNullOrWhiteSpace(parsed.PaymentIntentId))
        {
            var byIntent = await _payments.ListAsync(
                new PaymentSpecifications.ByPaymentIntent(parsed.PaymentIntentId),
                cancellationToken).ConfigureAwait(false);
            payment = byIntent.Count > 0 ? byIntent[0] : null;
        }

        if (payment is not null)
        {
            var outcome = await ApplyPaymentAsync(payment, parsed, nowUtc, cancellationToken).ConfigureAwait(false);
            if (outcome.IsFailure)
            {
                return Result<WebhookResultDto>.Failure(outcome.Error!);
            }
        }

        await _events.AddAsync(
            PaymentWebhookEvent.Create(parsed.EventId, parsed.EventType, nowUtc),
            cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return Result<WebhookResultDto>.Success(new WebhookResultDto(true, false));
    }

    private async Task<Result> ApplyPaymentAsync(
        Payment payment,
        PaymentWebhookResult parsed,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        if (parsed.IsSuccess)
        {
            if (payment.Status is PaymentStatus.Succeeded or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded)
            {
                return Result.Success();
            }

            if (payment.Status != PaymentStatus.Pending)
            {
                return Result.Failure(new Error("Payment.InvalidState", "Payment can no longer succeed.", ErrorType.Conflict));
            }

            payment.MarkSucceeded(parsed.PaymentIntentId, nowUtc);
            var appointment = await _appointments.GetByIdAsync(payment.AppointmentId, cancellationToken).ConfigureAwait(false);
            if (appointment is null)
            {
                return Result.Failure(new Error("Appointment.NotFound", "Appointment was not found.", ErrorType.NotFound));
            }

            if (appointment.Status is AppointmentStatus.Expired or AppointmentStatus.Cancelled or AppointmentStatus.NoShow)
            {
                var refundResult = await _gateway.RefundAsync(new RefundRequest(
                    payment.StripePaymentIntentId ?? string.Empty,
                    payment.AmountMinor,
                    payment.CurrencyCode,
                    "Slot no longer available when payment succeeded",
                    $"late:{parsed.EventId}"), cancellationToken).ConfigureAwait(false);
                if (!refundResult.Succeeded)
                {
                    return Result.Failure(new Error("Payment.RefundFailed", refundResult.FailureReason ?? "Automatic refund failed.", ErrorType.Failure));
                }

                var refund = Refund.Create(payment.Id, payment.AmountMinor, payment.CurrencyCode, "Late payment after hold expiry");
                refund.MarkSucceeded(refundResult.RefundId);
                payment.RecordRefund(payment.AmountMinor);
                await _refunds.AddAsync(refund, cancellationToken).ConfigureAwait(false);
                return Result.Success();
            }

            if (appointment.Status is AppointmentStatus.Held or AppointmentStatus.PendingPayment)
            {
                if (appointment.Status == AppointmentStatus.Held)
                {
                    appointment.MarkPendingPayment();
                }

                appointment.Confirm(nowUtc);
                await _cacheInvalidator.InvalidateProviderAsync(
                    appointment.ProviderId,
                    serviceId: appointment.ServiceId,
                    fromDate: DateOnly.FromDateTime(appointment.StartUtc),
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            return Result.Success();
        }

        if (payment.Status == PaymentStatus.Pending)
        {
            payment.MarkFailed(parsed.FailureReason);
        }

        return Result.Success();
    }

    private static Result<WebhookResultDto> Failure(string code, string message, ErrorType type)
        => Result<WebhookResultDto>.Failure(new Error(code, message, type));
}
