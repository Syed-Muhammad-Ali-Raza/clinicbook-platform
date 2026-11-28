namespace ClinicBook.Application.Common.Options;

/// <summary>
/// Configuration for the payment provider. Secrets are supplied via environment variables or Key Vault.
/// </summary>
public sealed class PaymentOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Stripe";

    /// <summary>Stripe secret API key. Never commit a real key.</summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Stripe webhook signing secret.</summary>
    public string WebhookSecret { get; set; } = string.Empty;

    /// <summary>URL to return to after a successful checkout.</summary>
    public string SuccessUrl { get; set; } = "http://localhost:5173/booking/success?session={CHECKOUT_SESSION_ID}";

    /// <summary>URL to return to after a cancelled checkout.</summary>
    public string CancelUrl { get; set; } = "http://localhost:5173/booking/cancelled";
}
