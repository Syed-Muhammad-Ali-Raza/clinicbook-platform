using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using MediatR;

namespace ClinicBook.Application.Features.Attachments.Queries.DownloadAttachmentContent;

/// <summary>Downloads decrypted attachment bytes through a validated signed URL.</summary>
/// <param name="AppointmentId">Appointment identifier from the route.</param>
/// <param name="AttachmentId">Attachment identifier from the route.</param>
/// <param name="ExpiresUtc">Expiry encoded in the signed URL.</param>
/// <param name="Signature">Signature encoded in the signed URL.</param>
public sealed record DownloadAttachmentContentQuery(
    Guid AppointmentId,
    Guid AttachmentId,
    DateTime ExpiresUtc,
    string Signature) : IRequest<Result<AttachmentDownloadDto>>;
