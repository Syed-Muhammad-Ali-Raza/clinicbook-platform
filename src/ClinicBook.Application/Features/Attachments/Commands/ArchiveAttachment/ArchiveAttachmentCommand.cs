using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Attachments.Commands.ArchiveAttachment;

/// <summary>Soft deletes an attachment and removes its stored bytes.</summary>
/// <param name="AttachmentId">Attachment identifier.</param>
public sealed record ArchiveAttachmentCommand(Guid AttachmentId) : IRequest<Result>, ITransactionalCommand;
