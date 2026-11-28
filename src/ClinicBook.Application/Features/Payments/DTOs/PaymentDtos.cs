namespace ClinicBook.Application.Features.Payments.DTOs;

/// <summary>Input for creating a hosted checkout session.</summary>
public sealed record CheckoutSessionRequest(
    Guid AppointmentId,
    long AmountMinor,
    string CurrencyCode,
    string Description,
    string IdempotencyKey,
    string SuccessUrl,
    string CancelUrl);

/// <summary>Result of creating a hosted checkout session.</summary>
public sealed record CheckoutSessionResult(string SessionId, string Url);

/// <summary>Verified, normalized payment webhook data.</summary>
public sealed record PaymentWebhookResult(
    string EventId,
    string EventType,
    string? CheckoutSessionId,
    string? PaymentIntentId,
    bool IsSuccess,
    string? FailureReason);

/// <summary>Input for a provider refund.</summary>
public sealed record RefundRequest(
    string PaymentIntentId,
    long AmountMinor,
    string CurrencyCode,
    string Reason,
    string IdempotencyKey);

/// <summary>Result of a provider refund.</summary>
public sealed record RefundResult(string RefundId, bool Succeeded, string? FailureReason);

/// <summary>Request to start checkout for an appointment.</summary>
public sealed record CreateCheckoutRequest(Guid AppointmentId);

/// <summary>Request to issue a refund.</summary>
public sealed record RefundPaymentRequest(long? AmountMinor, string Reason);

/// <summary>Payment data returned by the API.</summary>
public sealed record PaymentDto(
    Guid Id,
    Guid AppointmentId,
    long AmountMinor,
    string CurrencyCode,
    string Status,
    string? CheckoutUrl,
    DateTime? PaidAtUtc);

/// <summary>Checkout response returned by the API.</summary>
public sealed record CheckoutDto(Guid PaymentId, string CheckoutUrl, string Status);

/// <summary>Refund response returned by the API.</summary>
public sealed record RefundDto(Guid Id, Guid PaymentId, long AmountMinor, string Status, string? StripeRefundId);

/// <summary>Webhook processing response.</summary>
public sealed record WebhookResultDto(bool Processed, bool Duplicate);
