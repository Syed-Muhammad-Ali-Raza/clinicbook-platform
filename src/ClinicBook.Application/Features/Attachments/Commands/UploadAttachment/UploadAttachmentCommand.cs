using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Attachments.Commands.UploadAttachment;

/// <summary>Uploads and encrypts a validated attachment for an appointment.</summary>
/// <param name="AppointmentId">Appointment identifier.</param>
/// <param name="FileName">Original file name.</param>
/// <param name="ContentType">Declared MIME type.</param>
/// <param name="Length">Declared content length in bytes.</param>
/// <param name="Content">File bytes.</param>
/// <param name="IdempotencyKey">Optional client idempotency key.</param>
#pragma warning disable CA1819 // Uploaded file bytes are intentionally passed as an array.
public sealed record UploadAttachmentCommand(
    Guid AppointmentId,
    string FileName,
    string ContentType,
    long Length,
    byte[] Content,
    string? IdempotencyKey = null)
    : IRequest<Result<AttachmentDto>>, ITransactionalCommand;
#pragma warning restore CA1819
