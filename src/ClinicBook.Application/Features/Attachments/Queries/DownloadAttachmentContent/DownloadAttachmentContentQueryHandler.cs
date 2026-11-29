using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.MedicalRecords;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Attachments.Queries.DownloadAttachmentContent;

/// <summary>
/// Validates a signed, unexpired URL and returns decrypted content only to authorized users.
/// </summary>
public sealed class DownloadAttachmentContentQueryHandler
    : IRequestHandler<DownloadAttachmentContentQuery, Result<AttachmentDownloadDto>>
{
    private readonly IRepository<Attachment> _attachments;
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Provider> _providers;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IEncryptionService _encryption;
    private readonly IFileStorageService _storage;
    private readonly IAttachmentUrlSigner _signer;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public DownloadAttachmentContentQueryHandler(
        IRepository<Attachment> attachments,
        IRepository<Appointment> appointments,
        IRepository<Provider> providers,
        ICurrentUser currentUser,
        IClock clock,
        IEncryptionService encryption,
        IFileStorageService storage,
        IAttachmentUrlSigner signer,
        IAuditService audit)
    {
        _attachments = attachments;
        _appointments = appointments;
        _providers = providers;
        _currentUser = currentUser;
        _clock = clock;
        _encryption = encryption;
        _storage = storage;
        _signer = signer;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<AttachmentDownloadDto>> Handle(
        DownloadAttachmentContentQuery request,
        CancellationToken cancellationToken)
    {
        var expiresUtc = NormalizeUtc(request.ExpiresUtc);
        if (expiresUtc <= NormalizeUtc(_clock.UtcNow))
        {
            return Failure("Attachment.LinkExpired", "The download link has expired.", ErrorType.Validation);
        }

        if (!_signer.TryValidate(request.AttachmentId, expiresUtc, request.Signature))
        {
            return Failure("Attachment.InvalidSignature", "The download link signature is invalid.", ErrorType.Validation);
        }

        var matches = await _attachments.ListAsync(
            new MedicalRecordSpecifications.AttachmentById(request.AttachmentId),
            cancellationToken).ConfigureAwait(false);
        if (matches.Count == 0 || matches[0].AppointmentId != request.AppointmentId)
        {
            return Failure("Attachment.NotFound", "Attachment was not found.", ErrorType.NotFound);
        }

        var attachment = matches[0];
        var appointment = await _appointments.GetByIdAsync(attachment.AppointmentId, cancellationToken).ConfigureAwait(false);
        if (appointment is null)
        {
            return Failure("Attachment.NotFound", "Appointment was not found.", ErrorType.NotFound);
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
            return Result<AttachmentDownloadDto>.Failure(guardError);
        }

        var encryptedContent = await _storage.ReadAsync(attachment.StorageKey, cancellationToken).ConfigureAwait(false);
        var content = _encryption.DecryptBytes(encryptedContent);
        var fileName = _encryption.Decrypt(attachment.EncryptedFileName);

        await _audit.LogAsync(
            action: "Attachment.Download",
            outcome: "Success",
            userId: _currentUser.UserId,
            entityType: "Attachment",
            entityId: attachment.Id.ToString(),
            details: "Attachment content downloaded.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<AttachmentDownloadDto>.Success(AttachmentMapper.ToDownloadDto(attachment, fileName, content));
    }

    private static Result<AttachmentDownloadDto> Failure(string code, string message, ErrorType type)
        => Result<AttachmentDownloadDto>.Failure(new Error(code, message, type));

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
