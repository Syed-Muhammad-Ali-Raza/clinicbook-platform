using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Application.Features.Payments;

/// <summary>Reusable specifications for payment queries.</summary>
public static class PaymentSpecifications
{
    /// <summary>Payments for an appointment.</summary>
    public sealed class ByAppointment : Specification<Payment>
    {
        /// <summary>Initializes the specification.</summary>
        public ByAppointment(Guid appointmentId)
            => Criteria = p => p.AppointmentId == appointmentId && !p.IsDeleted;
    }

    /// <summary>Payment with a given provider checkout session.</summary>
    public sealed class ByCheckoutSession : Specification<Payment>
    {
        /// <summary>Initializes the specification.</summary>
        public ByCheckoutSession(string sessionId)
            => Criteria = p => p.StripeCheckoutSessionId == sessionId && !p.IsDeleted;
    }

    /// <summary>Payment with a given provider payment intent.</summary>
    public sealed class ByPaymentIntent : Specification<Payment>
    {
        /// <summary>Initializes the specification.</summary>
        public ByPaymentIntent(string paymentIntentId)
            => Criteria = p => p.StripePaymentIntentId == paymentIntentId && !p.IsDeleted;
    }

    /// <summary>Payment with a given client idempotency key.</summary>
    public sealed class ByIdempotencyKey : Specification<Payment>
    {
        /// <summary>Initializes the specification.</summary>
        public ByIdempotencyKey(string key)
            => Criteria = p => p.IdempotencyKey == key && !p.IsDeleted;
    }

    /// <summary>Processed webhook event with the given provider event id.</summary>
    public sealed class WebhookEventById : Specification<PaymentWebhookEvent>
    {
        /// <summary>Initializes the specification.</summary>
        public WebhookEventById(string stripeEventId)
            => Criteria = e => e.StripeEventId == stripeEventId;
    }

    /// <summary>Succeeded payments.</summary>
    public sealed class Succeeded : Specification<Payment>
    {
        /// <summary>Initializes the specification.</summary>
        public Succeeded()
            => Criteria = p => p.Status == PaymentStatus.Succeeded && !p.IsDeleted;
    }
}
