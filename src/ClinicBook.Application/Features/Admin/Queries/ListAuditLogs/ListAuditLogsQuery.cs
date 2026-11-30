using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;

namespace ClinicBook.Application.Features.Admin.Queries.ListAuditLogs;

/// <summary>Requests a filtered page of audit log entries.</summary>
public sealed record ListAuditLogsQuery(
    DateTime? FromUtc,
    DateTime? ToUtc,
    string? UserId,
    string? Action,
    string? Outcome,
    string? EntityType,
    string? EntityId,
    int Page = 1,
    int PageSize = 20)
    : IQuery<Result<PagedResult<AuditLogDto>>>, IAuthorizedRequest
{
    /// <inheritdoc />
    public IReadOnlyCollection<string> Roles => [AdminRoles.Admin];
}
