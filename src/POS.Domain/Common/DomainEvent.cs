// -----------------------------------------------------------------------------
// File: Common/DomainEvent.cs
// Purpose: Defines a lightweight domain-event base type.
// Scope: Step 3 event-friendly modeling support for future sync/event pipelines.
// -----------------------------------------------------------------------------

namespace POS.Domain.Common;

/// <summary>
/// Base record for immutable domain events.
/// </summary>
public abstract record DomainEvent
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DomainEvent"/> class.
    /// </summary>
    /// <param name="aggregateId">Aggregate identifier that emitted this event.</param>
    /// <param name="eventType">Event type name.</param>
    /// <param name="occurredAtUtc">Optional UTC timestamp override.</param>
    /// <exception cref="ArgumentException">Thrown when required text fields are empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when timestamp kind is unspecified.</exception>
    protected DomainEvent(string aggregateId, string eventType, DateTime? occurredAtUtc = null)
    {
        AggregateId = EnsureRequiredText(aggregateId, nameof(aggregateId));
        EventType = EnsureRequiredText(eventType, nameof(eventType));

        DateTime timestamp = occurredAtUtc ?? DateTime.UtcNow;
        if (timestamp.Kind == DateTimeKind.Unspecified)
        {
            throw new ArgumentOutOfRangeException(nameof(occurredAtUtc), "Timestamp kind must be UTC or Local.");
        }

        OccurredAtUtc = timestamp.Kind == DateTimeKind.Utc ? timestamp : timestamp.ToUniversalTime();
    }

    /// <summary>
    /// Gets the aggregate identifier that emitted this event.
    /// </summary>
    public string AggregateId { get; }

    /// <summary>
    /// Gets the event type name.
    /// </summary>
    public string EventType { get; }

    /// <summary>
    /// Gets the UTC timestamp when the event occurred.
    /// </summary>
    public DateTime OccurredAtUtc { get; }

    private static string EnsureRequiredText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        return value.Trim();
    }
}