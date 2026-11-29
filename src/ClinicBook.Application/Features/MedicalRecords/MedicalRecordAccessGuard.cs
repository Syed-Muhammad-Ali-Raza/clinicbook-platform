using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.MedicalRecords;

/// <summary>
/// Resource-based authorization for medical notes and attachments.
/// </summary>
public static class MedicalRecordAccessGuard
{
    private const string AdminRole = "Admin";
    private const string DoctorRole = "Doctor";
    private const string ClinicManagerRole = "ClinicManager";
    private const string ReceptionistRole = "Receptionist";

    /// <summary>
    /// Returns an error when the current user may not access the medical record.
    /// </summary>
    /// <param name="patientId">Owning patient identifier (or linked identity user id).</param>
    /// <param name="providerUserId">Identity user id linked to the treating provider.</param>
    /// <param name="clinicId">Clinic that owns the record.</param>
    /// <param name="currentUser">Current principal.</param>
    /// <param name="requireWrite">True when the operation mutates the record.</param>
    /// <returns>An error when access is denied; otherwise null.</returns>
    public static Error? Check(
        Guid patientId,
        Guid providerUserId,
        Guid clinicId,
        ICurrentUser currentUser,
        bool requireWrite)
    {
        if (!currentUser.IsAuthenticated || !currentUser.UserId.HasValue)
        {
            return Error.Unauthorized("MedicalRecord.Unauthenticated", "Authentication is required.");
        }

        var userId = currentUser.UserId.Value;
        var isOwner = userId == patientId;
        var isAdmin = HasRole(currentUser, AdminRole);
        var isTreatingDoctor = HasRole(currentUser, DoctorRole) && providerUserId == userId;
        var isClinicManager = HasRole(currentUser, ClinicManagerRole);
        var isReceptionist = HasRole(currentUser, ReceptionistRole);

        var allowed = isAdmin ||
                      isTreatingDoctor ||
                      isClinicManager ||
                      (!requireWrite && (isOwner || isReceptionist));

        if (!allowed)
        {
            return Error.Forbidden(
                "MedicalRecord.Forbidden",
                requireWrite
                    ? "You may not modify this medical record."
                    : "You may not access this medical record.");
        }

        if (currentUser.ClinicId.HasValue && currentUser.ClinicId.Value != clinicId)
        {
            return Error.Forbidden("MedicalRecord.Forbidden", "The record is outside your clinic scope.");
        }

        return null;
    }

    private static bool HasRole(ICurrentUser currentUser, string role)
        => currentUser.Roles.Any(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase)) ||
           string.Equals(currentUser.Role, role, StringComparison.OrdinalIgnoreCase);
}
