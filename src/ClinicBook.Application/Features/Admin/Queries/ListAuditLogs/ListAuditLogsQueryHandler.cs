using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Models;
using ClinicBook.Application.Features.Admin.DTOs;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Application.Features.Admin.Queries.ListAuditLogs;

/// <summary>Lists audit log entries and records that the audit trail was accessed.</summary>
public sealed class ListAuditLogsQueryHandler : IRequestHandler<ListAuditLogsQuery, Result<PagedResult<AuditLogDto>>>
{
    private readonly IRepository<AuditLog> _auditLogs;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditService _audit;

    /// <summary>Initializes the handler.</summary>
    public ListAuditLogsQueryHandler(
        IRepository<AuditLog> auditLogs,
        ICurrentUser currentUser,
        IAuditService audit)
    {
        _auditLogs = auditLogs;
        _currentUser = currentUser;
        _audit = audit;
    }

    /// <inheritdoc />
    public async Task<Result<PagedResult<AuditLogDto>>> Handle(
        ListAuditLogsQuery request,
        CancellationToken cancellationToken)
    {
        var page = Math.Max(request.Page, 1);
        var pageSize = Math.Clamp(request.PageSize, 1, PagedQuery.MaxPageSize);
        var spec = new AuditLogsSpec(request, page, pageSize);
        var countSpec = new AuditLogsSpec(request, page, pageSize, applyPaging: false);

        var items = await _auditLogs.ListAsync(spec, cancellationToken).ConfigureAwait(false);
        var total = await _auditLogs.CountAsync(countSpec, cancellationToken).ConfigureAwait(false);

        await _audit.LogAsync(
            action: "Admin.AuditLogsListed",
            userId: _currentUser.UserId,
            entityType: "AuditLog",
            details: "Audit trail searched.",
            cancellationToken: cancellationToken).ConfigureAwait(false);

        var dtos = items.Select(AuditLogDto.FromEntity).ToList();
        return Result<PagedResult<AuditLogDto>>.Success(
            new PagedResult<AuditLogDto>(dtos, total, page, pageSize));
    }

    private sealed class AuditLogsSpec : Specification<AuditLog>
    {
        public AuditLogsSpec(ListAuditLogsQuery request, int page, int pageSize, bool applyPaging = true)
        {
            var from = Normalize(request.FromUtc);
            var to = Normalize(request.ToUtc);
            var userId = string.IsNullOrWhiteSpace(request.UserId) ? null : request.UserId.Trim();
            var action = string.IsNullOrWhiteSpace(request.Action) ? null : request.Action.Trim();
            var outcome = string.IsNullOrWhiteSpace(request.Outcome) ? null : request.Outcome.Trim();
            var entityType = string.IsNullOrWhiteSpace(request.EntityType) ? null : request.EntityType.Trim();
            var entityId = string.IsNullOrWhiteSpace(request.EntityId) ? null : request.EntityId.Trim();

            Criteria = log =>
                (!from.HasValue || log.OccurredAtUtc >= from.Value) &&
                (!to.HasValue || log.OccurredAtUtc <= to.Value) &&
                (userId == null || log.UserId == userId) &&
                (action == null || log.Action.StartsWith(action, StringComparison.OrdinalIgnoreCase)) &&
                (outcome == null || log.Outcome == outcome) &&
                (entityType == null || log.EntityType == entityType) &&
                (entityId == null || log.EntityId == entityId);

            ApplyOrderByDescending(log => log.OccurredAtUtc);
            if (applyPaging)
            {
                ApplyPaging((page - 1) * pageSize, pageSize);
            }
        }

        private static DateTime? Normalize(DateTime? value) => value?.Kind switch
        {
            null => null,
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value!.Value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value!.Value, DateTimeKind.Utc)
        };
    }
}
