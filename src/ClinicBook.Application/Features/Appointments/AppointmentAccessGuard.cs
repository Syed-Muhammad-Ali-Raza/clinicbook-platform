using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;

namespace ClinicBook.Application.Features.Appointments;

/// <summary>
/// Resource-based authorization for appointments. Patients may only access their own
/// appointments; staff may access appointments in their clinic scope.
/// </summary>
public static class AppointmentAccessGuard
{
    private static readonly string[] StaffRoles = ["Admin", "ClinicManager", "Doctor", "Receptionist"];

    /// <summary>Returns an error when the current user may not access the appointment.</summary>
    public static Error? Check(Appointment appointment, Guid patientId, ICurrentUser currentUser)
    {
        if (!currentUser.IsAuthenticated || !currentUser.UserId.HasValue)
        {
            return new Error("Appointment.Unauthenticated", "Authentication is required.", ErrorType.Unauthorized);
        }

        if (appointment.PatientId == patientId)
        {
            return null;
        }

        var isStaff = currentUser.Roles.Any(role => StaffRoles.Contains(role, StringComparer.OrdinalIgnoreCase));
        if (!isStaff)
        {
            return new Error("Appointment.Forbidden", "You may only access your own appointments.", ErrorType.Forbidden);
        }

        if (currentUser.ClinicId.HasValue && appointment.ClinicId != currentUser.ClinicId.Value)
        {
            return new Error("Appointment.Forbidden", "The appointment is outside your clinic scope.", ErrorType.Forbidden);
        }

        return null;
    }
}
