using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Admin.Queries.GetNoShowReport;

/// <summary>Requests a no-show report for a UTC window.</summary>
public sealed record GetNoShowReportQuery(DateTime? FromUtc, DateTime? ToUtc, Guid? ClinicId)
    : IQuery<Result<NoShowReportDto>>, IAuthorizedRequest
{
    /// <inheritdoc />
    public IReadOnlyCollection<string> Roles => [AdminRoles.Admin];
}
