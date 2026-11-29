using System.Text;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.MedicalRecords.Commands.CreateMedicalNote;

/// <summary>Creates and stores an encrypted medical note after a write-access check.</summary>
public sealed class CreateMedicalNoteCommandHandler : IRequestHandler<CreateMedicalNoteCommand, Result<MedicalNoteDto>>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<MedicalNote> _notes;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IClock _clock;
    private readonly IEncryptionService _encryption;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public CreateMedicalNoteCommandHandler(
        IRepository<Appointment> appointments,
        IRepository<Provider> providers,
        IRepository<MedicalNote> notes,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IClock clock,
        IEncryptionService encryption,
        IAuditService audit)
    {
        _appointments = appointments;
        _providers = providers;
        _notes = notes;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _clock = clock;
        _encryption = encryption;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<MedicalNoteDto>> Handle(CreateMedicalNoteCommand request, CancellationToken cancellationToken)
    {
        var appointment = await _appointments.GetByIdAsync(request.AppointmentId, cancellationToken).ConfigureAwait(false);
        if (appointment is null)
        {
            return Failure("MedicalNote.NotFound", "Appointment was not found.", ErrorType.NotFound);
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
            return Result<MedicalNoteDto>.Failure(guardError);
        }

        var encryptedContent = _encryption.EncryptBytes(Encoding.UTF8.GetBytes(request.Content));
        var note = MedicalNote.Create(
            appointment.Id,
            appointment.PatientId,
            appointment.ProviderId,
            appointment.ClinicId,
            request.Title,
            encryptedContent,
            _clock.UtcNow);

        await _notes.AddAsync(note, cancellationToken).ConfigureAwait(false);
        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "MedicalNote.Create",
            outcome: "Success",
            userId: _currentUser.UserId,
            entityType: "MedicalNote",
            entityId: note.Id.ToString(),
            details: "Medical note created.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        return Result<MedicalNoteDto>.Success(MedicalNoteMapper.ToDto(note, _encryption.Decrypt(note.EncryptedContent)));
    }

    private static Result<MedicalNoteDto> Failure(string code, string message, ErrorType type)
        => Result<MedicalNoteDto>.Failure(new Error(code, message, type));
}
