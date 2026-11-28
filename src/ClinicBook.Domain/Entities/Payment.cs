using ClinicBook.Domain.Common;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Payment attempt for an appointment. Card data never enters this aggregate.
/// </summary>
public sealed class Payment : AuditableEntity
{
    /// <summary>Appointment being paid for.</summary>
    public Guid AppointmentId { get; private set; }

    /// <summary>Amount in minor currency units.</summary>
    public long AmountMinor { get; private set; }

    /// <summary>ISO 4217 currency code.</summary>
    public string CurrencyCode { get; private set; } = "USD";

    /// <summary>Current state of the payment.</summary>
    public PaymentStatus Status { get; private set; }

    /// <summary>Client-provided idempotency key for checkout creation.</summary>
    public string IdempotencyKey { get; private set; } = string.Empty;

    /// <summary>Stripe Checkout Session id, once created.</summary>
    public string? StripeCheckoutSessionId { get; private set; }

    /// <summary>Hosted checkout URL returned to the patient.</summary>
    public string? CheckoutUrl { get; private set; }

    /// <summary>Stripe PaymentIntent id, once reported by a webhook.</summary>
    public string? StripePaymentIntentId { get; private set; }

    /// <summary>UTC time payment succeeded.</summary>
    public DateTime? PaidAtUtc { get; private set; }

    /// <summary>Failure detail reported by the payment provider.</summary>
    public string? FailureReason { get; private set; }

    /// <summary>Total amount refunded in minor currency units.</summary>
    public long RefundedMinor { get; private set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Appointment navigation.</summary>
    public Appointment? Appointment { get; private set; }

    /// <summary>Creates a pending payment.</summary>
    public static Payment Create(Guid appointmentId, long amountMinor, string currencyCode, string idempotencyKey)
        => new()
        {
            AppointmentId = appointmentId,
            AmountMinor = amountMinor,
            CurrencyCode = currencyCode,
            IdempotencyKey = idempotencyKey,
            Status = PaymentStatus.Pending
        };

    /// <summary>Attaches the provider checkout session identifier.</summary>
    public void AttachCheckoutSession(string sessionId, string checkoutUrl)
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new InvalidOperationException("Only a pending payment can be attached to a checkout session.");
        }

        StripeCheckoutSessionId = sessionId;
        CheckoutUrl = checkoutUrl;
    }

    /// <summary>Records a successful payment.</summary>
    public void MarkSucceeded(string? paymentIntentId, DateTime nowUtc)
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot mark payment as succeeded from {Status}.");
        }

        Status = PaymentStatus.Succeeded;
        StripePaymentIntentId = paymentIntentId;
        PaidAtUtc = NormalizeUtc(nowUtc);
        FailureReason = null;
    }

    /// <summary>Records a failed payment.</summary>
    public void MarkFailed(string? reason)
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot mark payment as failed from {Status}.");
        }

        Status = PaymentStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Payment failed." : reason.Trim();
    }

    /// <summary>Records a refund against this payment.</summary>
    public void RecordRefund(long amountMinor)
    {
        if (Status is not (PaymentStatus.Succeeded or PaymentStatus.PartiallyRefunded or PaymentStatus.Refunded))
        {
            throw new InvalidOperationException($"Cannot refund a payment in {Status}.");
        }

        if (amountMinor <= 0 || amountMinor > AmountMinor - RefundedMinor)
        {
            throw new ArgumentOutOfRangeException(nameof(amountMinor), "Refund amount exceeds the refundable balance.");
        }

        RefundedMinor += amountMinor;
        Status = RefundedMinor == AmountMinor ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
