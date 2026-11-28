using ClinicBook.Application.Features.Payments.Commands.CreateCheckout;
using ClinicBook.Application.Features.Payments.Commands.ProcessPaymentWebhook;
using ClinicBook.Application.Features.Payments.Commands.RefundPayment;
using ClinicBook.Application.Features.Payments.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Payment endpoints. All provider interactions happen behind MediatR handlers.
/// </summary>
[Route("api/v1/payments")]
public sealed class PaymentsController(IMediator mediator) : ApiControllerBase(mediator)
{
    /// <summary>Creates a hosted checkout session for a held appointment.</summary>
    [HttpPost("checkout")]
    [EnableRateLimiting("booking")]
    public async Task<IActionResult> Checkout(
        [FromBody] CreateCheckoutRequest request,
        CancellationToken cancellationToken)
    {
        var idempotencyKey = Request.Headers["Idempotency-Key"].ToString();
        return ToActionResult(await Mediator.Send(
            new CreateCheckoutCommand(request.AppointmentId, idempotencyKey),
            cancellationToken).ConfigureAwait(false));
    }

    /// <summary>
    /// Receives Stripe webhooks. The signature is verified in the application handler;
    /// CSRF protection does not apply because this endpoint has no browser session.
    /// </summary>
    [HttpPost("webhook")]
    [AllowAnonymous]
    public async Task<IActionResult> Webhook(CancellationToken cancellationToken)
    {
        var payload = await new StreamReader(Request.Body).ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        var signature = Request.Headers["Stripe-Signature"].ToString();
        return ToActionResult(await Mediator.Send(
            new ProcessPaymentWebhookCommand(payload, signature),
            cancellationToken).ConfigureAwait(false));
    }

    /// <summary>Refunds a captured payment.</summary>
    [HttpPost("{id:guid}/refund")]
    public async Task<IActionResult> Refund(
        Guid id,
        [FromBody] RefundPaymentRequest? request,
        CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(
            new RefundPaymentCommand(id, request?.AmountMinor, request?.Reason ?? "Administrative refund"),
            cancellationToken).ConfigureAwait(false));
}
