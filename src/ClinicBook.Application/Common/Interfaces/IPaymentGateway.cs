using ClinicBook.Application.Features.Payments.DTOs;

namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Abstraction over the external payment provider. Infrastructure supplies the concrete implementation.
/// </summary>
public interface IPaymentGateway
{
    /// <summary>Creates a hosted checkout session for an appointment payment.</summary>
    Task<CheckoutSessionResult> CreateCheckoutSessionAsync(CheckoutSessionRequest request, CancellationToken cancellationToken);

    /// <summary>Verifies the webhook signature and extracts the relevant event data.</summary>
    PaymentWebhookResult VerifyWebhook(string payload, string signature);

    /// <summary>Refunds a captured payment.</summary>
    Task<RefundResult> RefundAsync(RefundRequest request, CancellationToken cancellationToken);
}
