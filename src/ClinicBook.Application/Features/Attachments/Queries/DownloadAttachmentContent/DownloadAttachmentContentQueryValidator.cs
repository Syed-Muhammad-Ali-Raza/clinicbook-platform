using FluentValidation;

namespace ClinicBook.Application.Features.Attachments.Queries.DownloadAttachmentContent;

/// <summary>Validates signed download requests.</summary>
public sealed class DownloadAttachmentContentQueryValidator : AbstractValidator<DownloadAttachmentContentQuery>
{
    /// <summary>Initializes the validator.</summary>
    public DownloadAttachmentContentQueryValidator()
    {
        RuleFor(x => x.AppointmentId).NotEmpty();
        RuleFor(x => x.AttachmentId).NotEmpty();
        RuleFor(x => x.ExpiresUtc).NotEmpty();
        RuleFor(x => x.Signature).NotEmpty().MaximumLength(256);
    }
}
