using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Admin.Queries.GetUtilizationReport;

/// <summary>Requests a provider utilization report for a UTC window.</summary>
public sealed record GetUtilizationReportQuery(DateTime? FromUtc, DateTime? ToUtc, Guid? ClinicId, Guid? ProviderId)
    : IQuery<Result<UtilizationReportDto>>, IAuthorizedRequest
{
    /// <inheritdoc />
    public IReadOnlyCollection<string> Roles => [AdminRoles.Admin];
}
