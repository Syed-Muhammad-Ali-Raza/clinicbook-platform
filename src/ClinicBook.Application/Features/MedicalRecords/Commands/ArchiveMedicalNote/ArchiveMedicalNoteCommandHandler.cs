using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.MedicalRecords.Commands.ArchiveMedicalNote;

/// <summary>Archives a medical note after a write-access check.</summary>
public sealed class ArchiveMedicalNoteCommandHandler : IRequestHandler<ArchiveMedicalNoteCommand, Result>
{
    private readonly IRepository<MedicalNote> _notes;
    private readonly IRepository<Provider> _providers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public ArchiveMedicalNoteCommandHandler(
        IRepository<MedicalNote> notes,
        IRepository<Provider> providers,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        IAuditService audit)
    {
        _notes = notes;
        _providers = providers;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(ArchiveMedicalNoteCommand request, CancellationToken cancellationToken)
    {
        var matches = await _notes.ListAsync(new MedicalRecordSpecifications.NoteById(request.NoteId), cancellationToken).ConfigureAwait(false);
        if (matches.Count == 0)
        {
            return Result.Failure(new Error("MedicalNote.NotFound", "Medical note was not found.", ErrorType.NotFound));
        }

        var note = matches[0];
        var provider = await _providers.GetByIdAsync(note.ProviderId, cancellationToken).ConfigureAwait(false);
        var guardError = MedicalRecordAccessGuard.Check(
            note.PatientId,
            provider?.UserId ?? Guid.Empty,
            note.ClinicId,
            _currentUser,
            requireWrite: true);
        if (guardError is not null)
        {
            return Result.Failure(guardError);
        }

        note.Archive(_clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "MedicalNote.Archive",
            outcome: "Success",
            userId: _currentUser.UserId,
            entityType: "MedicalNote",
            entityId: note.Id.ToString(),
            details: "Medical note archived.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result.Success();
    }
}
