using ClinicBook.Domain.Entities;

namespace ClinicBook.Application.Features.Admin.DTOs;

/// <summary>Role names accepted by the administrative user-management API.</summary>
public static class AdminRoles
{
    /// <summary>Platform administrator.</summary>
    public const string Admin = "Admin";

    /// <summary>Clinic manager.</summary>
    public const string ClinicManager = "ClinicManager";

    /// <summary>Doctor.</summary>
    public const string Doctor = "Doctor";

    /// <summary>Receptionist.</summary>
    public const string Receptionist = "Receptionist";

    /// <summary>Patient.</summary>
    public const string Patient = "Patient";

    /// <summary>All assignable roles.</summary>
    public static readonly IReadOnlyCollection<string> All = [Admin, ClinicManager, Doctor, Receptionist, Patient];
}

/// <summary>Money totals in a single ISO currency.</summary>
public sealed record MoneyDto(string CurrencyCode, long GrossMinor, long RefundedMinor, long NetMinor);

/// <summary>One day of revenue in a single ISO currency.</summary>
public sealed record RevenuePointDto(DateTime DateUtc, string CurrencyCode, long GrossMinor, long RefundedMinor, long NetMinor);

/// <summary>Revenue report for a UTC window, grouped by currency.</summary>
public sealed record RevenueReportDto(
    DateTime FromUtc,
    DateTime ToUtc,
    Guid? ClinicId,
    IReadOnlyList<MoneyDto> TotalsByCurrency,
    IReadOnlyList<RevenuePointDto> Points);

/// <summary>Completed versus no-show report for a UTC window.</summary>
public sealed record NoShowReportDto(
    DateTime FromUtc,
    DateTime ToUtc,
    Guid? ClinicId,
    int Completed,
    int NoShows,
    decimal NoShowRatePercent);

/// <summary>Booked versus available provider minutes for a UTC window.</summary>
public sealed record UtilizationReportDto(
    DateTime FromUtc,
    DateTime ToUtc,
    Guid? ClinicId,
    Guid? ProviderId,
    int BookedMinutes,
    int AvailableMinutes,
    decimal UtilizationPercent);

/// <summary>Administrative dashboard key performance indicators.</summary>
public sealed record AdminDashboardSummaryDto(
    DateTime FromUtc,
    DateTime ToUtc,
    Guid? ClinicId,
    IReadOnlyList<MoneyDto> RevenueByCurrency,
    int Bookings,
    int CompletedAppointments,
    decimal UtilizationPercent,
    decimal NoShowRatePercent);

/// <summary>Audit log entry for administrative review.</summary>
public sealed record AuditLogDto(
    Guid Id,
    DateTime OccurredAtUtc,
    string? UserId,
    string Action,
    string? EntityType,
    string? EntityId,
    string Outcome,
    string? Details,
    string? IpAddress,
    string? TraceId)
{
    /// <summary>Maps an audit log entity to its API representation.</summary>
    public static AuditLogDto FromEntity(AuditLog log) => new(
        log.Id,
        log.OccurredAtUtc,
        log.UserId,
        log.Action,
        log.EntityType,
        log.EntityId,
        log.Outcome,
        log.Details,
        log.IpAddress,
        log.TraceId);
}

/// <summary>Identity user summary for administrative management.</summary>
public sealed record AdminUserDto(
    Guid Id,
    string Email,
    string? DisplayName,
    Guid? ClinicId,
    bool IsActive,
    bool EmailConfirmed,
    IReadOnlyList<string> Roles);

/// <summary>Request body for replacing a user's administrative roles and scope.</summary>
public sealed record UpdateAdminUserRequest(
    IReadOnlyCollection<string> Roles,
    Guid? ClinicId,
    bool IsActive);
