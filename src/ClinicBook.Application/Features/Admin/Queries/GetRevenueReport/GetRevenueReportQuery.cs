using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Admin.Queries.GetRevenueReport;

/// <summary>Requests a revenue report for a UTC window.</summary>
public sealed record GetRevenueReportQuery(DateTime? FromUtc, DateTime? ToUtc, Guid? ClinicId)
    : IQuery<Result<RevenueReportDto>>, IAuthorizedRequest
{
    /// <inheritdoc />
    public IReadOnlyCollection<string> Roles => [AdminRoles.Admin];
}
