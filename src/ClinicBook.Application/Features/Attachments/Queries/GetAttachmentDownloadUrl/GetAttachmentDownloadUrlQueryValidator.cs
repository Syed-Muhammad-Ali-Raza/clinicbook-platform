using FluentValidation;

namespace ClinicBook.Application.Features.Attachments.Queries.GetAttachmentDownloadUrl;

/// <summary>Validates signed URL requests.</summary>
public sealed class GetAttachmentDownloadUrlQueryValidator : AbstractValidator<GetAttachmentDownloadUrlQuery>
{
    /// <summary>Initializes the validator.</summary>
    public GetAttachmentDownloadUrlQueryValidator() => RuleFor(x => x.AttachmentId).NotEmpty();
}
