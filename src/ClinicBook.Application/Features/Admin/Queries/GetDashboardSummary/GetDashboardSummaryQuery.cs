using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Admin.Queries.GetDashboardSummary;

/// <summary>Requests administrative dashboard KPIs for a UTC window.</summary>
public sealed record GetDashboardSummaryQuery(DateTime? FromUtc, DateTime? ToUtc, Guid? ClinicId)
    : IQuery<Result<AdminDashboardSummaryDto>>, IAuthorizedRequest
{
    /// <inheritdoc />
    public IReadOnlyCollection<string> Roles => [AdminRoles.Admin];
}
