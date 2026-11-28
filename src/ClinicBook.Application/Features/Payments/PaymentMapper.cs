using ClinicBook.Application.Features.Payments.DTOs;
using ClinicBook.Domain.Entities;

namespace ClinicBook.Application.Features.Payments;

/// <summary>Maps payment aggregates to API DTOs.</summary>
public static class PaymentMapper
{
    /// <summary>Maps a payment to its public representation.</summary>
    public static PaymentDto ToDto(Payment payment)
        => new(
            payment.Id,
            payment.AppointmentId,
            payment.AmountMinor,
            payment.CurrencyCode,
            payment.Status.ToString(),
            payment.CheckoutUrl,
            payment.PaidAtUtc);

    /// <summary>Maps a refund to its public representation.</summary>
    public static RefundDto ToDto(Refund refund)
        => new(refund.Id, refund.PaymentId, refund.AmountMinor, refund.Status.ToString(), refund.StripeRefundId);
}
