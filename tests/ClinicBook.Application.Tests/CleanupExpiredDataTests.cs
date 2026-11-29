using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Application.Common.Options;
using ClinicBook.Application.Features.Maintenance.Commands.CleanupExpiredData;
using ClinicBook.Domain.Entities;
using ClinicBook.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace ClinicBook.Application.Tests;

public sealed class CleanupExpiredDataTests
{
    private static readonly DateTime Now = new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Handle_ShouldRemoveAgedRecordsFromAllRepositories()
    {
        var expiredToken = new RefreshToken { ExpiresAtUtc = Now.AddDays(-1) };
        var oldAudit = new AuditLog { OccurredAtUtc = Now.AddDays(-100) };
        var oldNotification = Notification.Create(Guid.NewGuid(), NotificationChannel.InApp, "Old", "Body", null, null);
        var oldOutbox = OutboxMessage.Create("Event", "{}", Now.AddDays(-10));
        oldOutbox.MarkProcessed(Now.AddDays(-10));

        var tokens = CreateRepository([expiredToken]);
        var audits = CreateRepository([oldAudit]);
        var notifications = CreateRepository([oldNotification]);
        var outbox = CreateRepository([oldOutbox]);

        var handler = new CleanupExpiredDataCommandHandler(
            tokens.Object,
            audits.Object,
            notifications.Object,
            outbox.Object,
            Mock.Of<IClock>(c => c.UtcNow == Now),
            Options.Create(new CleanupOptions
            {
                AuditLogRetentionDays = 90,
                NotificationRetentionDays = 30,
                OutboxRetentionDays = 7
            }));

        var result = await handler.Handle(new CleanupExpiredDataCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        tokens.Verify(r => r.Remove(expiredToken), Times.Once);
        audits.Verify(r => r.Remove(oldAudit), Times.Once);
        notifications.Verify(r => r.Remove(oldNotification), Times.Once);
        outbox.Verify(r => r.Remove(oldOutbox), Times.Once);
    }

    private static Mock<IRepository<T>> CreateRepository<T>(IReadOnlyList<T> items) where T : Domain.Common.BaseEntity
    {
        var repository = new Mock<IRepository<T>>();
        repository
            .Setup(r => r.ListAsync(It.IsAny<ISpecification<T>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(items);
        return repository;
    }
}
