using FluentValidation;

namespace ClinicBook.Application.Features.Payments.Commands.ProcessPaymentWebhook;

/// <summary>Validates webhook requests.</summary>
public sealed class ProcessPaymentWebhookCommandValidator : AbstractValidator<ProcessPaymentWebhookCommand>
{
    /// <summary>Initializes the validator.</summary>
    public ProcessPaymentWebhookCommandValidator()
    {
        RuleFor(x => x.Payload).NotEmpty();
        RuleFor(x => x.Signature).NotEmpty();
    }
}
