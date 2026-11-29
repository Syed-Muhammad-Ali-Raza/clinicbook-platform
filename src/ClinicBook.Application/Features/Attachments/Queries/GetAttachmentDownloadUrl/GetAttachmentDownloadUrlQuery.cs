using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Attachments.Queries.GetAttachmentDownloadUrl;

/// <summary>Creates a short-lived signed download URL for an attachment.</summary>
/// <param name="AttachmentId">Attachment identifier.</param>
public sealed record GetAttachmentDownloadUrlQuery(Guid AttachmentId) : IRequest<Result<string>>;
