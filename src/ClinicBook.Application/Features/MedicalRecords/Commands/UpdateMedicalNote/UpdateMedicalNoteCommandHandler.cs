using System.Text;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.MedicalRecords.Commands.UpdateMedicalNote;

/// <summary>Updates note content after a write-access check.</summary>
public sealed class UpdateMedicalNoteCommandHandler : IRequestHandler<UpdateMedicalNoteCommand, Result<MedicalNoteDto>>
{
    private readonly IRepository<MedicalNote> _notes;
    private readonly IRepository<Provider> _providers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IEncryptionService _encryption;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public UpdateMedicalNoteCommandHandler(
        IRepository<MedicalNote> notes,
        IRepository<Provider> providers,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        IEncryptionService encryption,
        IAuditService audit)
    {
        _notes = notes;
        _providers = providers;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _encryption = encryption;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<MedicalNoteDto>> Handle(UpdateMedicalNoteCommand request, CancellationToken cancellationToken)
    {
        var matches = await _notes.ListAsync(new MedicalRecordSpecifications.NoteById(request.NoteId), cancellationToken).ConfigureAwait(false);
        if (matches.Count == 0)
        {
            return Failure("MedicalNote.NotFound", "Medical note was not found.", ErrorType.NotFound);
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
            return Result<MedicalNoteDto>.Failure(guardError);
        }

        note.Update(
            request.Title,
            _encryption.EncryptBytes(Encoding.UTF8.GetBytes(request.Content)),
            _clock.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "MedicalNote.Update",
            outcome: "Success",
            userId: _currentUser.UserId,
            entityType: "MedicalNote",
            entityId: note.Id.ToString(),
            details: "Medical note updated.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<MedicalNoteDto>.Success(MedicalNoteMapper.ToDto(note, _encryption.Decrypt(note.EncryptedContent)));
    }

    private static Result<MedicalNoteDto> Failure(string code, string message, ErrorType type)
        => Result<MedicalNoteDto>.Failure(new Error(code, message, type));
}
