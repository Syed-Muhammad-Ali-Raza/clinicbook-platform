using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Application.Features.Appointments;

/// <summary>Reusable specifications for booking queries.</summary>
public static class AppointmentSpecifications
{
    /// <summary>Active appointments overlapping a UTC interval.</summary>
    public sealed class OverlappingAppointments : Specification<Appointment>
    {
        /// <summary>Initializes the specification.</summary>
        public OverlappingAppointments(Guid providerId, DateTime startUtc, DateTime endUtc)
        {
            Criteria = a => a.ProviderId == providerId &&
                            a.StartUtc < endUtc &&
                            a.EndUtc > startUtc &&
                            !a.IsDeleted &&
                            (a.Status == AppointmentStatus.Held ||
                             a.Status == AppointmentStatus.PendingPayment ||
                             a.Status == AppointmentStatus.Confirmed);
        }
    }

    /// <summary>Active, unexpired holds overlapping a UTC interval.</summary>
    public sealed class OverlappingHolds : Specification<SlotHold>
    {
        /// <summary>Initializes the specification.</summary>
        public OverlappingHolds(Guid providerId, DateTime startUtc, DateTime endUtc, DateTime nowUtc)
        {
            Criteria = h => h.ProviderId == providerId &&
                            h.StartUtc < endUtc &&
                            h.EndUtc > startUtc &&
                            h.Status == SlotHoldStatus.Active &&
                            h.ExpiresAtUtc > nowUtc &&
                            !h.IsDeleted;
        }
    }

    /// <summary>Patient profile for an identity user.</summary>
    public sealed class PatientByUser : Specification<Patient>
    {
        /// <summary>Initializes the specification.</summary>
        public PatientByUser(Guid userId)
            => Criteria = p => p.UserId == userId && !p.IsDeleted;
    }

    /// <summary>Appointments belonging to a patient.</summary>
    public sealed class ByPatient : Specification<Appointment>
    {
        /// <summary>Initializes the specification.</summary>
        public ByPatient(Guid patientId)
        {
            Criteria = a => a.PatientId == patientId && !a.IsDeleted;
            AddInclude("Service");
            AddInclude("Provider");
        }
    }

    /// <summary>Expired active holds.</summary>
    public sealed class ExpiredHolds : Specification<SlotHold>
    {
        /// <summary>Initializes the specification.</summary>
        public ExpiredHolds(DateTime nowUtc)
        {
            Criteria = h => h.Status == SlotHoldStatus.Active && h.ExpiresAtUtc <= nowUtc && !h.IsDeleted;
            EnableTracking();
        }
    }
}
