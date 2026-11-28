using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Payments.DTOs;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace ClinicBook.Infrastructure.Payments;

/// <summary>
/// Stripe implementation of the payment gateway abstraction. Card data is handled entirely by Stripe.
/// </summary>
public sealed class StripePaymentGateway : IPaymentGateway
{
    private readonly Lazy<StripeClient> _client;
    private readonly IOptions<PaymentOptions> _options;

    /// <summary>Initializes the gateway. The API client is created only when an API call is needed.</summary>
    public StripePaymentGateway(IOptions<PaymentOptions> options)
    {
        _options = options;
        _client = new Lazy<StripeClient>(() => new StripeClient(options.Value.SecretKey));
    }

    /// <inheritdoc />
    public async Task<CheckoutSessionResult> CreateCheckoutSessionAsync(
        CheckoutSessionRequest request,
        CancellationToken cancellationToken)
    {
        var service = new SessionService(_client.Value);
        var options = new SessionCreateOptions
        {
            Mode = "payment",
            ClientReferenceId = request.AppointmentId.ToString(),
            SuccessUrl = request.SuccessUrl,
            CancelUrl = request.CancelUrl,
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = request.CurrencyCode.ToLowerInvariant(),
                        UnitAmount = request.AmountMinor,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = request.Description
                        }
                    }
                }
            ],
            Metadata = new Dictionary<string, string>
            {
                ["appointmentId"] = request.AppointmentId.ToString(),
                ["idempotencyKey"] = request.IdempotencyKey
            }
        };

        var session = await service.CreateAsync(
            options,
            new RequestOptions { IdempotencyKey = request.IdempotencyKey },
            cancellationToken).ConfigureAwait(false);

        return new CheckoutSessionResult(session.Id, session.Url ?? string.Empty);
    }

    /// <inheritdoc />
    public PaymentWebhookResult VerifyWebhook(string payload, string signature)
    {
        var stripeEvent = EventUtility.ConstructEvent(payload, signature, _options.Value.WebhookSecret);
        string? sessionId = null;
        string? paymentIntentId = null;
        var isSuccess = false;
        string? failureReason = null;

        if (stripeEvent.Data?.Object is Session session)
        {
            sessionId = session.Id;
            paymentIntentId = session.PaymentIntent?.Id;
            isSuccess = string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase);
            failureReason = session.PaymentStatus == "unpaid" ? "Checkout session was not paid." : null;
        }
        else if (stripeEvent.Data?.Object is PaymentIntent intent)
        {
            paymentIntentId = intent.Id;
            isSuccess = string.Equals(intent.Status, "succeeded", StringComparison.OrdinalIgnoreCase);
            failureReason = intent.LastPaymentError?.Message;
        }

        return new PaymentWebhookResult(
            stripeEvent.Id,
            stripeEvent.Type,
            sessionId,
            paymentIntentId,
            isSuccess,
            failureReason);
    }

    /// <inheritdoc />
    public async Task<RefundResult> RefundAsync(RefundRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PaymentIntentId))
        {
            return new RefundResult(string.Empty, false, "Payment intent is missing.");
        }

        var service = new RefundService(_client.Value);
        var options = new RefundCreateOptions
        {
            PaymentIntent = request.PaymentIntentId,
            Amount = request.AmountMinor,
            Reason = "requested_by_customer",
            Metadata = new Dictionary<string, string>
            {
                ["reason"] = request.Reason,
                ["idempotencyKey"] = request.IdempotencyKey
            }
        };

        var refund = await service.CreateAsync(
            options,
            new RequestOptions { IdempotencyKey = request.IdempotencyKey },
            cancellationToken).ConfigureAwait(false);

        var succeeded = string.Equals(refund.Status, "succeeded", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(refund.Status, "pending", StringComparison.OrdinalIgnoreCase);
        return new RefundResult(refund.Id, succeeded, succeeded ? null : $"Refund status: {refund.Status}");
    }
}
