using ClinicBook.Application.Features.Attachments.Commands.ArchiveAttachment;
using ClinicBook.Application.Features.Attachments.Commands.UploadAttachment;
using ClinicBook.Application.Features.Attachments.Queries.DownloadAttachmentContent;
using ClinicBook.Application.Features.Attachments.Queries.GetAttachmentDownloadUrl;
using ClinicBook.Application.Features.Attachments.Queries.ListAppointmentAttachments;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClinicBook.Api.Controllers;

/// <summary>
/// Encrypted attachment endpoints. All validation, scanning and authorization happens in handlers.
/// </summary>
[Route("api/v1/appointments/{appointmentId:guid}/attachments")]
public sealed class AttachmentsController(IMediator mediator) : ApiControllerBase(mediator)
{
    /// <summary>Uploads an attachment using multipart form data.</summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(10_000_000)]
    [EnableRateLimiting("medical-records")]
    public async Task<IActionResult> Upload(
        Guid appointmentId,
        [FromForm] IFormFile file,
        CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, cancellationToken).ConfigureAwait(false);

        var idempotencyKey = Request.Headers["Idempotency-Key"].ToString();
        var result = await Mediator.Send(
            new UploadAttachmentCommand(
                appointmentId,
                file.FileName,
                file.ContentType,
                file.Length,
                stream.ToArray(),
                string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey),
            cancellationToken).ConfigureAwait(false);
        return ToActionResult(result, created: true);
    }

    /// <summary>Lists attachment metadata for an appointment.</summary>
    [HttpGet]
    public async Task<IActionResult> List(
        Guid appointmentId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
        => ToActionResult(await Mediator.Send(
            new ListAppointmentAttachmentsQuery(appointmentId, page, pageSize),
            cancellationToken).ConfigureAwait(false));

    /// <summary>Creates a short-lived signed download URL.</summary>
    [HttpGet("{attachmentId:guid}/download-url")]
    public async Task<IActionResult> DownloadUrl(
        Guid appointmentId,
        Guid attachmentId,
        CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(
            new GetAttachmentDownloadUrlQuery(attachmentId),
            cancellationToken).ConfigureAwait(false));

    /// <summary>Downloads decrypted content when the signed URL is valid and unexpired.</summary>
    [HttpGet("{attachmentId:guid}/content")]
    public async Task<IActionResult> Content(
        Guid appointmentId,
        Guid attachmentId,
        [FromQuery] DateTime expires,
        [FromQuery] string signature,
        CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(
            new DownloadAttachmentContentQuery(appointmentId, attachmentId, expires, signature),
            cancellationToken).ConfigureAwait(false);
        return result.IsFailure
            ? ProblemFromError(result.Error!)
            : File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    /// <summary>Archives an attachment and deletes its stored bytes.</summary>
    [HttpDelete("{attachmentId:guid}")]
    [EnableRateLimiting("medical-records")]
    public async Task<IActionResult> Archive(Guid appointmentId, Guid attachmentId, CancellationToken cancellationToken)
        => ToActionResult(await Mediator.Send(new ArchiveAttachmentCommand(attachmentId), cancellationToken).ConfigureAwait(false));
}
