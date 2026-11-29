using ClinicBook.Domain.Common;
using ClinicBook.Domain.Enums;

namespace ClinicBook.Domain.Entities;

/// <summary>
/// Durable outbox message used to publish domain events reliably.
/// </summary>
public sealed class OutboxMessage : AuditableEntity
{
    /// <summary>Fully qualified event type name.</summary>
    public string EventType { get; private set; } = string.Empty;

    /// <summary>Serialized event payload.</summary>
    public string Payload { get; private set; } = string.Empty;

    /// <summary>UTC time the event occurred.</summary>
    public DateTime OccurredOnUtc { get; private set; }

    /// <summary>UTC time the message was processed.</summary>
    public DateTime? ProcessedAtUtc { get; private set; }

    /// <summary>Number of failed processing attempts.</summary>
    public int FailedAttempts { get; private set; }

    /// <summary>Last processing error, if any.</summary>
    public string? LastError { get; private set; }

    /// <summary>Current processing status.</summary>
    public OutboxStatus Status { get; private set; } = OutboxStatus.Pending;

    /// <summary>Optimistic concurrency token.</summary>
    public uint RowVersion { get; private set; }

    /// <summary>Creates a pending outbox message.</summary>
    public static OutboxMessage Create(string eventType, string payload, DateTime occurredOnUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventType);
        ArgumentException.ThrowIfNullOrWhiteSpace(payload);

        return new OutboxMessage
        {
            EventType = eventType.Trim(),
            Payload = payload,
            OccurredOnUtc = NormalizeUtc(occurredOnUtc),
            Status = OutboxStatus.Pending
        };
    }

    /// <summary>Marks the message as processed.</summary>
    public void MarkProcessed(DateTime nowUtc)
    {
        Status = OutboxStatus.Processed;
        ProcessedAtUtc = NormalizeUtc(nowUtc);
        LastError = null;
    }

    /// <summary>Records a processing failure.</summary>
    public void MarkFailed(string error, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);

        Status = OutboxStatus.Failed;
        FailedAttempts++;
        LastError = error.Trim();
        ProcessedAtUtc = NormalizeUtc(nowUtc);
    }

    private static DateTime NormalizeUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
