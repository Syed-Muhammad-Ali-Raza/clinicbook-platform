using ClinicBook.Domain.Common;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Idempotency ledger for payment provider webhook events.
/// </summary>
public sealed class PaymentWebhookEvent : BaseEntity
{
    /// <summary>Provider's unique event identifier.</summary>
    public string StripeEventId { get; private set; } = string.Empty;

    /// <summary>Event type reported by the provider.</summary>
    public string EventType { get; private set; } = string.Empty;

    /// <summary>UTC time the event was processed.</summary>
    public DateTime ProcessedAtUtc { get; private set; }

    /// <summary>Creates a processed webhook event record.</summary>
    public static PaymentWebhookEvent Create(string stripeEventId, string eventType, DateTime processedAtUtc)
        => new()
        {
            StripeEventId = stripeEventId,
            EventType = eventType,
            ProcessedAtUtc = processedAtUtc.Kind == DateTimeKind.Utc
                ? processedAtUtc
                : DateTime.SpecifyKind(processedAtUtc, DateTimeKind.Utc)
        };
}
