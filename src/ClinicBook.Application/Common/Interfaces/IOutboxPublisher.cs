using ClinicBook.Domain.Entities;

namespace ClinicBook.Application.Common.Interfaces;

/// <summary>
/// Publishes outbox messages to application handlers.
/// </summary>
public interface IOutboxPublisher
{
    /// <summary>Publishes a persisted outbox message.</summary>
    Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default);
}
