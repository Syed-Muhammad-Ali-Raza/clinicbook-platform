using ClinicBook.Application.Features.Admin.DTOs;

namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Computes read-only administrative reports from application data.
/// </summary>
public interface IAdminReportService
{
    /// <summary>Computes dashboard KPIs for a UTC window.</summary>
    Task<AdminDashboardSummaryDto> GetDashboardSummaryAsync(DateTime fromUtc, DateTime toUtc, Guid? clinicId, CancellationToken cancellationToken = default);

    /// <summary>Computes revenue totals and daily points for a UTC window.</summary>
    Task<RevenueReportDto> GetRevenueReportAsync(DateTime fromUtc, DateTime toUtc, Guid? clinicId, CancellationToken cancellationToken = default);

    /// <summary>Computes the completed/no-show rate for a UTC window.</summary>
    Task<NoShowReportDto> GetNoShowReportAsync(DateTime fromUtc, DateTime toUtc, Guid? clinicId, CancellationToken cancellationToken = default);

    /// <summary>Computes booked versus available provider minutes for a UTC window.</summary>
    Task<UtilizationReportDto> GetUtilizationReportAsync(DateTime fromUtc, DateTime toUtc, Guid? clinicId, Guid? providerId, CancellationToken cancellationToken = default);
}
