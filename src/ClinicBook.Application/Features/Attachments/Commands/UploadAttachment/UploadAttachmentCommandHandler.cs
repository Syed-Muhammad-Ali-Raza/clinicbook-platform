using System.Security.Cryptography;
using System.Text;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.MedicalRecords;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Attachments.Commands.UploadAttachment;

/// <summary>
/// Validates, scans, encrypts and stores an attachment. File names and file content are never logged.
/// </summary>
public sealed class UploadAttachmentCommandHandler : IRequestHandler<UploadAttachmentCommand, Result<AttachmentDto>>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<Attachment> _attachments;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IEncryptionService _encryption;
    private readonly IFileStorageService _storage;
    private readonly IVirusScanner _virusScanner;
    private readonly IOptions<FileStorageOptions> _options;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public UploadAttachmentCommandHandler(
        IRepository<Appointment> appointments,
        IRepository<Provider> providers,
        IRepository<Attachment> attachments,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        IEncryptionService encryption,
        IFileStorageService storage,
        IVirusScanner virusScanner,
        IOptions<FileStorageOptions> options,
        IAuditService audit)
    {
        _appointments = appointments;
        _providers = providers;
        _attachments = attachments;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _encryption = encryption;
        _storage = storage;
        _virusScanner = virusScanner;
        _options = options;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<AttachmentDto>> Handle(UploadAttachmentCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _appointments.GetByIdAsync(request.AppointmentId, cancellationToken).ConfigureAwait(false);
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
            requireWrite: true);
        if (guardError is not null)
        {
            return Result<AttachmentDto>.Failure(guardError);
        }

        if (!string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            var existing = await _attachments.ListAsync(
                new MedicalRecordSpecifications.AttachmentByIdempotency(appointment.Id, request.IdempotencyKey),
                cancellationToken).ConfigureAwait(false);
            if (existing.Count > 0)
            {
                return Result<AttachmentDto>.Success(
                    AttachmentMapper.ToDto(existing[0], _encryption.Decrypt(existing[0].EncryptedFileName)));
            }
        }

        if (!AllowedFileTypes.IsAllowed(request.FileName, request.ContentType, request.Content))
        {
            return Failure("Attachment.InvalidFile", "The file type is not allowed.", ErrorType.Validation);
        }

        if (request.Length <= 0 || request.Length > _options.Value.MaxFileSizeBytes ||
            request.Content.LongLength != request.Length)
        {
            return Failure("Attachment.TooLarge", "The file exceeds the allowed upload size.", ErrorType.Validation);
        }

        var scan = await _virusScanner.ScanAsync(request.Content, request.FileName, cancellationToken).ConfigureAwait(false);
        if (!scan.IsClean)
        {
            return Failure("Attachment.Infected", "The file was rejected by the malware scan.", ErrorType.Validation);
        }

        var safeFileName = Path.GetFileName(request.FileName);
        var encryptedFileName = _encryption.EncryptBytes(Encoding.UTF8.GetBytes(safeFileName));
        var encryptedContent = _encryption.EncryptBytes(request.Content);
        var storageKey = await _storage.StoreAsync(encryptedContent, cancellationToken).ConfigureAwait(false);

        var attachment = Attachment.Create(
            appointment.Id,
            appointment.PatientId,
            appointment.ProviderId,
            appointment.ClinicId,
            encryptedFileName,
            request.ContentType,
            request.Length,
            Convert.ToHexString(SHA256.HashData(request.Content)),
            storageKey,
            _clock.UtcNow,
            request.IdempotencyKey);
        attachment.MarkScanClean();

        await _attachments.AddAsync(attachment, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Attachment.Upload",
            outcome: "Success",
            userId: _currentUser.UserId,
            entityType: "Attachment",
            entityId: attachment.Id.ToString(),
            details: "Attachment uploaded and scanned.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<AttachmentDto>.Success(AttachmentMapper.ToDto(attachment, safeFileName));
    }

    private static Result<AttachmentDto> Failure(string code, string message, ErrorType type)
        => Result<AttachmentDto>.Failure(new Error(code, message, type));
}
