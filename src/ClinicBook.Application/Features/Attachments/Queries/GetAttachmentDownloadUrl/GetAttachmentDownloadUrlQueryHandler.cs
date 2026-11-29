using System.Globalization;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.MedicalRecords;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Attachments.Queries.GetAttachmentDownloadUrl;

/// <summary>Signs a short-lived download URL after a read-access check.</summary>
public sealed class GetAttachmentDownloadUrlQueryHandler : IRequestHandler<GetAttachmentDownloadUrlQuery, Result<string>>
{
    private readonly IRepository<Attachment> _attachments;
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Provider> _providers;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IAttachmentUrlSigner _signer;
    private readonly IOptions<FileStorageOptions> _options;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public GetAttachmentDownloadUrlQueryHandler(
        IRepository<Attachment> attachments,
        IRepository<Appointment> appointments,
        IRepository<Provider> providers,
        ICurrentUser currentUser,
        IClock clock,
        IAttachmentUrlSigner signer,
        IOptions<FileStorageOptions> options,
        IAuditService audit)
    {
        _attachments = attachments;
        _appointments = appointments;
        _providers = providers;
        _currentUser = currentUser;
        _clock = clock;
        _signer = signer;
        _options = options;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<string>> Handle(GetAttachmentDownloadUrlQuery request, CancellationToken cancellationToken)
    {
        var matches = await _attachments.ListAsync(
            new MedicalRecordSpecifications.AttachmentById(request.AttachmentId),
            cancellationToken).ConfigureAwait(false);
        if (matches.Count == 0)
        {
            return Result<string>.Failure(new Error("Attachment.NotFound", "Attachment was not found.", ErrorType.NotFound));
        }

        var attachment = matches[0];
        var appointment = await _appointments.GetByIdAsync(attachment.AppointmentId, cancellationToken).ConfigureAwait(false);
        if (appointment is null)
        {
            return Result<string>.Failure(new Error("Attachment.NotFound", "Appointment was not found.", ErrorType.NotFound));
        }

        var provider = await _providers.GetByIdAsync(appointment.ProviderId, cancellationToken).ConfigureAwait(false);
        var guardError = MedicalRecordAccessGuard.Check(
            appointment.PatientId,
            provider?.UserId ?? Guid.Empty,
            appointment.ClinicId,
            _currentUser,
            requireWrite: false);
        if (guardError is not null)
        {
            return Result<string>.Failure(guardError);
        }

        var expiresUtc = NormalizeUtc(_clock.UtcNow.AddMinutes(Math.Clamp(_options.Value.SignedUrlMinutes, 1, 60)));
        var signature = _signer.Sign(attachment.Id, expiresUtc);
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"/api/v1/appointments/{attachment.AppointmentId}/attachments/{attachment.Id}/content?expires={expiresUtc:O}&signature={signature}");

        await _audit.LogAsync(
            action: "Attachment.DownloadUrl",
            outcome: "Success",
            userId: _currentUser.UserId,
            entityType: "Attachment",
            entityId: attachment.Id.ToString(),
            details: "Signed attachment download URL issued.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<string>.Success(url);
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
