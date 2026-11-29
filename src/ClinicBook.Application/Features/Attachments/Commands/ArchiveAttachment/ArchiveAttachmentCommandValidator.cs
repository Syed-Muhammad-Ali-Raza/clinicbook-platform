using FluentValidation;

namespace ClinicBook.Application.Features.Attachments.Commands.ArchiveAttachment;

/// <summary>Validates attachment archive requests.</summary>
public sealed class ArchiveAttachmentCommandValidator : AbstractValidator<ArchiveAttachmentCommand>
{
    /// <summary>Initializes the validator.</summary>
    public ArchiveAttachmentCommandValidator() => RuleFor(x => x.AttachmentId).NotEmpty();
}
