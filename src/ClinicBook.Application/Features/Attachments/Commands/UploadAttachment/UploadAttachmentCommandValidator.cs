using FluentValidation;

namespace ClinicBook.Application.Features.Attachments.Commands.UploadAttachment;

/// <summary>Validates attachment upload requests. Content inspection occurs in the handler.</summary>
public sealed class UploadAttachmentCommandValidator : AbstractValidator<UploadAttachmentCommand>
{
    /// <summary>Initializes the validator.</summary>
    public UploadAttachmentCommandValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(260);
        RuleFor(x => x.ContentType).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Length).GreaterThan(0);
        RuleFor(x => x.Content).NotEmpty();
        RuleFor(x => x.IdempotencyKey).MaximumLength(200).When(x => x.IdempotencyKey is not null);
    }
}
