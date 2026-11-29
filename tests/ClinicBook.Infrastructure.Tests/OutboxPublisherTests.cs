using ClinicBook.Domain.Entities;
using ClinicBook.Infrastructure.Outbox;
using FluentAssertions;
using MediatR;
using Xunit;

namespace ClinicBook.Infrastructure.Tests;

#pragma warning disable CA1822 // Interface implementations must remain instance members.
public sealed class OutboxPublisherTests
{
    [Fact]
    public async Task PublishAsync_ShouldRejectNonDomainEventType()
    {
        var publisher = new RecordingPublisher();
        var sut = new OutboxPublisher(publisher);
        var message = OutboxMessage.Create(
            "System.String, System.Private.CoreLib",
            "\"not a domain event\"",
            DateTime.UtcNow);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.PublishAsync(message));

        publisher.PublishCount.Should().Be(0);
    }

    private sealed class RecordingPublisher : IPublisher
    {
        public int PublishCount { get; private set; }

        public Task Publish(object notification, CancellationToken cancellationToken = default)
        {
            PublishCount++;
            return Task.CompletedTask;
        }

        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default)
            where TNotification : INotification
        {
            PublishCount++;
            return Task.CompletedTask;
        }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
            => Task.FromResult<TResponse>(default!);

        public Task<object?> Send(object request, CancellationToken cancellationToken = default)
            => Task.FromResult<object?>(null);
    }
}
