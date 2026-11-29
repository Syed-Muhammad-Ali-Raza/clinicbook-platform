using System.Text.Json;
using ClinicBook.Application.Common.Interfaces;
using ClinicBook.Domain.Common;
using ClinicBook.Domain.Entities;
using MediatR;

namespace ClinicBook.Infrastructure.Outbox;

/// <summary>
/// Publishes outbox messages by deserializing their event payload and dispatching through MediatR.
/// </summary>
public sealed class OutboxPublisher : IOutboxPublisher
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly IPublisher _publisher;

    /// <summary>Initializes the publisher.</summary>
    public OutboxPublisher(IPublisher publisher)
    {
        _publisher = publisher;
    }

    /// <inheritdoc />
    public async Task PublishAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        var eventType = ResolveType(message.EventType)
            ?? throw new InvalidOperationException($"Outbox event type '{message.EventType}' could not be resolved.");

        var payload = JsonSerializer.Deserialize(message.Payload, eventType, SerializerOptions)
            ?? throw new InvalidOperationException($"Outbox event '{message.EventType}' payload could not be deserialized.");

        await _publisher.Publish(payload, cancellationToken).ConfigureAwait(false);
    }

    private static Type? ResolveType(string eventTypeName)
    {
        // Only resolve known domain event types from the Domain assembly. Ignoring any
        // assembly-qualified suffix prevents a tampered outbox row from loading arbitrary
        // assemblies through Type.GetType.
        var fullName = eventTypeName.Split(',')[0].Trim();
        if (fullName.Length == 0)
        {
            return null;
        }

        var type = typeof(IDomainEvent).Assembly.GetType(fullName, throwOnError: false, ignoreCase: false);
        return type is not null && typeof(IDomainEvent).IsAssignableFrom(type) ? type : null;
    }
}
