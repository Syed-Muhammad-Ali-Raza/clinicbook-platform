using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Entities;

namespace ClinicBook.Application.Features.MedicalRecords;

/// <summary>Reusable specifications for medical record queries.</summary>
public static class MedicalRecordSpecifications
{
    /// <summary>Active notes for an appointment.</summary>
    public sealed class NotesForAppointment : Specification<MedicalNote>
    {
        /// <summary>Initializes the specification.</summary>
        /// <param name="appointmentId">Appointment identifier.</param>
        public NotesForAppointment(Guid appointmentId)
        {
            Criteria = n => n.AppointmentId == appointmentId && !n.IsDeleted;
            ApplyOrderByDescending(n => n.CreatedAtUtc);
        }
    }

    /// <summary>A single note, tracked for updates.</summary>
    public sealed class NoteById : Specification<MedicalNote>
    {
        /// <summary>Initializes the specification.</summary>
        /// <param name="id">Note identifier.</param>
        public NoteById(Guid id)
        {
            Criteria = n => n.Id == id && !n.IsDeleted;
            EnableTracking();
        }
    }

    /// <summary>Active attachments for an appointment.</summary>
    public sealed class AttachmentsForAppointment : Specification<Attachment>
    {
        /// <summary>Initializes the specification.</summary>
        /// <param name="appointmentId">Appointment identifier.</param>
        public AttachmentsForAppointment(Guid appointmentId)
        {
            Criteria = a => a.AppointmentId == appointmentId && !a.IsDeleted;
            ApplyOrderByDescending(a => a.CreatedAtUtc);
        }
    }

    /// <summary>A single attachment, tracked for updates.</summary>
    public sealed class AttachmentById : Specification<Attachment>
    {
        /// <summary>Initializes the specification.</summary>
        /// <param name="id">Attachment identifier.</param>
        public AttachmentById(Guid id)
        {
            Criteria = a => a.Id == id && !a.IsDeleted;
            EnableTracking();
        }
    }

    /// <summary>Previously uploaded attachment for the same appointment and idempotency key.</summary>
    public sealed class AttachmentByIdempotency : Specification<Attachment>
    {
        /// <summary>Initializes the specification.</summary>
        /// <param name="appointmentId">Appointment identifier.</param>
        /// <param name="idempotencyKey">Client-supplied idempotency key.</param>
        public AttachmentByIdempotency(Guid appointmentId, string idempotencyKey)
        {
            Criteria = a => a.AppointmentId == appointmentId &&
                            a.IdempotencyKey == idempotencyKey &&
                            !a.IsDeleted;
        }
    }
}
