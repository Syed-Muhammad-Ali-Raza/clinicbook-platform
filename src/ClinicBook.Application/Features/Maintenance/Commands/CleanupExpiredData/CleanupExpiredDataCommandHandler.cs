using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;
using Microsoft.Extensions.Options;

namespace ClinicBook.Application.Features.Maintenance.Commands.CleanupExpiredData;

/// <summary>
/// Handles <see cref="CleanupExpiredDataCommand"/>.
/// </summary>
public sealed class CleanupExpiredDataCommandHandler : IRequestHandler<CleanupExpiredDataCommand, Result>
{
    private const int BatchSize = 1000;

    private readonly IRepository<RefreshToken> _refreshTokens;
    private readonly IRepository<AuditLog> _auditLogs;
    private readonly IRepository<Notification> _notifications;
    private readonly IRepository<OutboxMessage> _outboxMessages;
    private readonly IClock _clock;
    private readonly IOptions<CleanupOptions> _options;

    /// <summary>Initializes a new instance of the <see cref="CleanupExpiredDataCommandHandler"/> class.</summary>
    public CleanupExpiredDataCommandHandler(
        IRepository<RefreshToken> refreshTokens,
        IRepository<AuditLog> auditLogs,
        IRepository<Notification> notifications,
        IRepository<OutboxMessage> outboxMessages,
        IClock clock,
        IOptions<CleanupOptions> options)
    {
        _refreshTokens = refreshTokens;
        _auditLogs = auditLogs;
        _notifications = notifications;
        _outboxMessages = outboxMessages;
        _clock = clock;
        _options = options;
    }

    /// <inheritdoc />
    public async Task<Result> Handle(CleanupExpiredDataCommand request, CancellationToken cancellationToken)
    {
        var nowUtc = _clock.UtcNow.ToUniversalTime();
        var settings = _options.Value;

        await RemoveAsync(_refreshTokens, new ExpiredRefreshTokens(nowUtc), cancellationToken).ConfigureAwait(false);
        await RemoveAsync(_auditLogs, new OldAuditLogs(nowUtc.AddDays(-settings.AuditLogRetentionDays)), cancellationToken).ConfigureAwait(false);
        await RemoveAsync(_notifications, new OldNotifications(nowUtc.AddDays(-settings.NotificationRetentionDays)), cancellationToken).ConfigureAwait(false);
        await RemoveAsync(_outboxMessages, new OldProcessedOutbox(nowUtc.AddDays(-settings.OutboxRetentionDays)), cancellationToken).ConfigureAwait(false);

        return Result.Success();
    }

    private static async Task RemoveAsync<T>(IRepository<T> repository, ISpecification<T> specification, CancellationToken cancellationToken)
        where T : BaseEntity
    {
        var entities = await repository.ListAsync(specification, cancellationToken).ConfigureAwait(false);
        foreach (var entity in entities)
        {
            repository.Remove(entity);
        }
    }

    private sealed class ExpiredRefreshTokens : Specification<RefreshToken>
    {
        public ExpiredRefreshTokens(DateTime nowUtc)
        {
            Criteria = token => token.ExpiresAtUtc < nowUtc;
            ApplyPaging(0, BatchSize);
            EnableTracking();
        }
    }

    private sealed class OldAuditLogs : Specification<AuditLog>
    {
        public OldAuditLogs(DateTime cutoffUtc)
        {
            Criteria = log => log.OccurredAtUtc < cutoffUtc;
            ApplyPaging(0, BatchSize);
            EnableTracking();
        }
    }

    private sealed class OldNotifications : Specification<Notification>
    {
        public OldNotifications(DateTime cutoffUtc)
        {
            Criteria = notification => notification.CreatedAtUtc < cutoffUtc;
            ApplyPaging(0, BatchSize);
            EnableTracking();
        }
    }

    private sealed class OldProcessedOutbox : Specification<OutboxMessage>
    {
        public OldProcessedOutbox(DateTime cutoffUtc)
        {
            Criteria = message => message.ProcessedAtUtc != null && message.ProcessedAtUtc < cutoffUtc;
            ApplyPaging(0, BatchSize);
            EnableTracking();
        }
    }
}
