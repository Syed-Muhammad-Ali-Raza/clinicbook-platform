using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.MedicalRecords.Queries.GetMedicalNote;

/// <summary>Returns a decrypted note after a read-access check.</summary>
public sealed class GetMedicalNoteQueryHandler : IRequestHandler<GetMedicalNoteQuery, Result<MedicalNoteDto>>
{
    private readonly IRepository<MedicalNote> _notes;
    private readonly IRepository<Provider> _providers;
    private readonly ICurrentUser _currentUser;
    private readonly IEncryptionService _encryption;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public GetMedicalNoteQueryHandler(
        IRepository<MedicalNote> notes,
        IRepository<Provider> providers,
        ICurrentUser currentUser,
        IEncryptionService encryption,
        IAuditService audit)
    {
        _notes = notes;
        _providers = providers;
        _currentUser = currentUser;
        _encryption = encryption;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<MedicalNoteDto>> Handle(GetMedicalNoteQuery request, CancellationToken cancellationToken)
    {
        var matches = await _notes.ListAsync(new MedicalRecordSpecifications.NoteById(request.NoteId), cancellationToken).ConfigureAwait(false);
        if (matches.Count == 0)
        {
            return Result<MedicalNoteDto>.Failure(new Error("MedicalNote.NotFound", "Medical note was not found.", ErrorType.NotFound));
        }

        var note = matches[0];
        var provider = await _providers.GetByIdAsync(note.ProviderId, cancellationToken).ConfigureAwait(false);
        var guardError = MedicalRecordAccessGuard.Check(
            note.PatientId,
            provider?.UserId ?? Guid.Empty,
            note.ClinicId,
            _currentUser,
            requireWrite: false);
        if (guardError is not null)
        {
            return Result<MedicalNoteDto>.Failure(guardError);
        }

        await _audit.LogAsync(
            action: "MedicalNote.Read",
            outcome: "Success",
            userId: _currentUser.UserId,
            entityType: "MedicalNote",
            entityId: note.Id.ToString(),
            details: "Medical note read.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<MedicalNoteDto>.Success(MedicalNoteMapper.ToDto(note, _encryption.Decrypt(note.EncryptedContent)));
    }
}
