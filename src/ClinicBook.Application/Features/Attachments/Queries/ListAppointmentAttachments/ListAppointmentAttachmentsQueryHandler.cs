using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.MedicalRecords;
using ClinicBook.Application.Features.MedicalRecords.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Attachments.Queries.ListAppointmentAttachments;

/// <summary>Returns paged attachment metadata with decrypted file names.</summary>
public sealed class ListAppointmentAttachmentsQueryHandler
    : IRequestHandler<ListAppointmentAttachmentsQuery, Result<PagedResult<AttachmentDto>>>
{
    private readonly IRepository<Appointment> _appointments;
    private readonly IRepository<Provider> _providers;
    private readonly IRepository<Attachment> _attachments;
    private readonly ICurrentUser _currentUser;
    private readonly IEncryptionService _encryption;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public ListAppointmentAttachmentsQueryHandler(
        IRepository<Appointment> appointments,
        IRepository<Provider> providers,
        IRepository<Attachment> attachments,
        ICurrentUser currentUser,
        IEncryptionService encryption,
        IAuditService audit)
    {
        _appointments = appointments;
        _providers = providers;
        _attachments = attachments;
        _currentUser = currentUser;
        _encryption = encryption;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AttachmentDto>>> Handle(
        ListAppointmentAttachmentsQuery request,
        CancellationToken cancellationToken)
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
            requireWrite: false);
        if (guardError is not null)
        {
            return Result<PagedResult<AttachmentDto>>.Failure(guardError);
        }

        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, PagedQuery.MaxPageSize);
        var skip = (page - 1) * pageSize;

        var items = await _attachments.ListAsync(
            new PagedAttachmentsForAppointment(appointment.Id, skip, pageSize),
            cancellationToken).ConfigureAwait(false);
        var total = await _attachments.CountAsync(
            new MedicalRecordSpecifications.AttachmentsForAppointment(appointment.Id),
            cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Attachment.List",
            outcome: "Success",
            userId: _currentUser.UserId,
            entityType: "Attachment",
            entityId: appointment.Id.ToString(),
            details: "Attachments listed.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var dtos = items.Select(a => AttachmentMapper.ToDto(a, _encryption.Decrypt(a.EncryptedFileName))).ToList();
        return Result<PagedResult<AttachmentDto>>.Success(new PagedResult<AttachmentDto>(dtos, total, page, pageSize));
    }

    private static Result<PagedResult<AttachmentDto>> Failure(string code, string message, ErrorType type)
        => Result<PagedResult<AttachmentDto>>.Failure(new Error(code, message, type));

    private sealed class PagedAttachmentsForAppointment : Specification<Attachment>
    {
        public PagedAttachmentsForAppointment(Guid appointmentId, int skip, int take)
        {
            Criteria = a => a.AppointmentId == appointmentId && !a.IsDeleted;
            ApplyOrderByDescending(a => a.CreatedAtUtc);
            ApplyPaging(skip, take);
        }
    }
}
