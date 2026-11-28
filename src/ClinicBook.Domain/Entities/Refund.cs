using ClinicBook.Domain.Common;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Refund issued through the payment provider.
/// </summary>
public sealed class Refund : AuditableEntity
{
    /// <summary>Payment being refunded.</summary>
    public Guid PaymentId { get; private set; }

    /// <summary>Amount refunded in minor currency units.</summary>
    public long AmountMinor { get; private set; }

    /// <summary>ISO 4217 currency code.</summary>
    public string CurrencyCode { get; private set; } = "USD";

    /// <summary>Reason for the refund.</summary>
    public string Reason { get; private set; } = string.Empty;

    /// <summary>Current state of the refund.</summary>
    public RefundStatus Status { get; private set; }

    /// <summary>Stripe refund identifier.</summary>
    public string? StripeRefundId { get; private set; }

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Payment navigation.</summary>
    public Payment? Payment { get; private set; }

    /// <summary>Creates a pending refund.</summary>
    public static Refund Create(Guid paymentId, long amountMinor, string currencyCode, string reason)
        => new()
        {
            PaymentId = paymentId,
            AmountMinor = amountMinor,
            CurrencyCode = currencyCode,
            Reason = string.IsNullOrWhiteSpace(reason) ? "Refund" : reason.Trim(),
            Status = RefundStatus.Pending
        };

    /// <summary>Marks the refund as succeeded.</summary>
    public void MarkSucceeded(string? stripeRefundId)
    {
        EnsurePending();
        Status = RefundStatus.Succeeded;
        StripeRefundId = stripeRefundId;
    }

    /// <summary>Marks the refund as failed.</summary>
    public void MarkFailed()
    {
        EnsurePending();
        Status = RefundStatus.Failed;
    }

    private void EnsurePending()
    {
        if (Status != RefundStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot change refund status from {Status}.");
        }
    }
}
