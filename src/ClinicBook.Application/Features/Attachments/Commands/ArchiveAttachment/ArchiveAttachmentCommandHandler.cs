using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.MedicalRecords;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Attachments.Commands.ArchiveAttachment;

/// <summary>Archives an attachment after a write-access check.</summary>
public sealed class ArchiveAttachmentCommandHandler : IRequestHandler<ArchiveAttachmentCommand, Result>
{
    private readonly IRepository<Attachment> _attachments;
    private readonly IRepository<Provider> _providers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IFileStorageService _storage;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public ArchiveAttachmentCommandHandler(
        IRepository<Attachment> attachments,
        IRepository<Provider> providers,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        IFileStorageService storage,
        IAuditService audit)
    {
        _attachments = attachments;
        _providers = providers;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _storage = storage;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(ArchiveAttachmentCommand request, CancellationToken cancellationToken)
    {
        var matches = await _attachments.ListAsync(
            new MedicalRecordSpecifications.AttachmentById(request.AttachmentId),
            cancellationToken).ConfigureAwait(false);
        if (matches.Count == 0)
        {
            return Result.Failure(new Error("Attachment.NotFound", "Attachment was not found.", ErrorType.NotFound));
        }

        var attachment = matches[0];
        var provider = await _providers.GetByIdAsync(attachment.ProviderId, cancellationToken).ConfigureAwait(false);
        var guardError = MedicalRecordAccessGuard.Check(
            attachment.PatientId,
            provider?.UserId ?? Guid.Empty,
            attachment.ClinicId,
            _currentUser,
            requireWrite: true);
        if (guardError is not null)
        {
            return Result.Failure(guardError);
        }

        var storageKey = attachment.StorageKey;
        attachment.Archive(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await _storage.DeleteAsync(storageKey, cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Attachment.Archive",
            outcome: "Success",
            userId: _currentUser.UserId,
            entityType: "Attachment",
            entityId: attachment.Id.ToString(),
            details: "Attachment archived.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result.Success();
    }
}
