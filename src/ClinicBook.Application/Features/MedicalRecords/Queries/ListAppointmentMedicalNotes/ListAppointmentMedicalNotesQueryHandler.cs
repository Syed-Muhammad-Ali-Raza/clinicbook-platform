using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.MedicalRecords.Queries.ListAppointmentMedicalNotes;

/// <summary>Returns a paged, decrypted list of notes after a read-access check.</summary>
public sealed class ListAppointmentMedicalNotesQueryHandler
    : IRequestHandler<ListAppointmentMedicalNotesQuery, Result<PagedResult<MedicalNoteDto>>>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<MedicalNote> _notes;
    private readonly ICurrentUser _currentUser;
    private readonly IEncryptionService _encryption;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public ListAppointmentMedicalNotesQueryHandler(
        IRepository<Appointment> appointments,
        IRepository<Provider> providers,
        IRepository<MedicalNote> notes,
        ICurrentUser currentUser,
        IEncryptionService encryption,
        IAuditService audit)
    {
        _appointments = appointments;
        _providers = providers;
        _notes = notes;
        _currentUser = currentUser;
        _encryption = encryption;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<MedicalNoteDto>>> Handle(
        ListAppointmentMedicalNotesQuery request,
        CancellationToken cancellationToken)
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
            requireWrite: false);
        if (guardError is not null)
        {
            return Result<PagedResult<MedicalNoteDto>>.Failure(guardError);
        }

        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, PagedQuery.MaxPageSize);
        var skip = (page - 1) * pageSize;

        var items = await _notes.ListAsync(
            new PagedNotesForAppointment(appointment.Id, skip, pageSize),
            cancellationToken).ConfigureAwait(false);
        var total = await _notes.CountAsync(
            new MedicalRecordSpecifications.NotesForAppointment(appointment.Id),
            cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "MedicalNote.List",
            outcome: "Success",
            userId: _currentUser.UserId,
            entityType: "MedicalNote",
            entityId: appointment.Id.ToString(),
            details: "Medical notes listed.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var dtos = items.Select(n => MedicalNoteMapper.ToDto(n, _encryption.Decrypt(n.EncryptedContent))).ToList();
        return Result<PagedResult<MedicalNoteDto>>.Success(new PagedResult<MedicalNoteDto>(dtos, total, page, pageSize));
    }

    private static Result<PagedResult<MedicalNoteDto>> Failure(string code, string message, ErrorType type)
        => Result<PagedResult<MedicalNoteDto>>.Failure(new Error(code, message, type));

    private sealed class PagedNotesForAppointment : Specification<MedicalNote>
    {
        public PagedNotesForAppointment(Guid appointmentId, int skip, int take)
        {
            Criteria = n => n.AppointmentId == appointmentId && !n.IsDeleted;
            ApplyOrderByDescending(n => n.CreatedAtUtc);
            ApplyPaging(skip, take);
        }
    }
}
