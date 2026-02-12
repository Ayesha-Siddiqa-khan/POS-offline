// -----------------------------------------------------------------------------
// File: Domain/BaseEntityAndDomainEventTests.cs
// Purpose: Verifies EntityBase and DomainEvent shared-domain guard/normalization.
// Scope: Step 40 domain test coverage for common domain primitives.
// -----------------------------------------------------------------------------

using POS.Domain.Common;
using Xunit;

namespace POS.Tests.Domain;

/// <summary>
/// Tests for <see cref="EntityBase"/> and <see cref="DomainEvent"/>.
/// </summary>
public sealed class BaseEntityAndDomainEventTests
{
    /// <summary>
    /// Verifies entity constructor trims IDs and converts local timestamps to UTC.
    /// </summary>
    [Fact]
    public void EntityBaseConstructor_WhenValid_ShouldNormalizeIdAndTimestamps()
    {
        DateTime createdAtLocal = new DateTime(2026, 2, 12, 8, 15, 0, DateTimeKind.Local);

        var entity = new TestEntity(" entity-1 ", createdAtLocal);

        Assert.Equal("entity-1", entity.Id);
        Assert.Equal(createdAtLocal.ToUniversalTime(), entity.CreatedAtUtc);
        Assert.Equal(entity.CreatedAtUtc, entity.UpdatedAtUtc);
    }

    /// <summary>
    /// Verifies entity constructor enforces required ID and timestamp-kind rules.
    /// </summary>
    [Fact]
    public void EntityBaseConstructor_WhenInvalid_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => new TestEntity(" ", DateTime.UtcNow));

        Assert.Throws<ArgumentOutOfRangeException>(() => new TestEntity(
            id: "entity-1",
            createdAtUtc: new DateTime(2026, 2, 12, 8, 15, 0, DateTimeKind.Unspecified)));
    }

    /// <summary>
    /// Verifies touch updates UpdatedAtUtc and normalizes local time values.
    /// </summary>
    [Fact]
    public void EntityBaseTouch_WhenValid_ShouldUpdateTimestamp()
    {
        var entity = new TestEntity("entity-1", DateTime.UtcNow.AddHours(-1));
        DateTime updatedAtLocal = new DateTime(2026, 2, 12, 9, 0, 0, DateTimeKind.Local);

        entity.TouchPublic(updatedAtLocal);

        Assert.Equal(updatedAtLocal.ToUniversalTime(), entity.UpdatedAtUtc);
    }

    /// <summary>
    /// Verifies touch rejects timestamps with unspecified kind.
    /// </summary>
    [Fact]
    public void EntityBaseTouch_WhenTimestampKindUnspecified_ShouldThrowArgumentOutOfRangeException()
    {
        var entity = new TestEntity("entity-1", DateTime.UtcNow);

        Assert.Throws<ArgumentOutOfRangeException>(() => entity.TouchPublic(
            new DateTime(2026, 2, 12, 9, 0, 0, DateTimeKind.Unspecified)));
    }

    /// <summary>
    /// Verifies domain-event constructor trims fields and normalizes timestamps.
    /// </summary>
    [Fact]
    public void DomainEventConstructor_WhenValid_ShouldNormalizeFields()
    {
        DateTime occurredAtLocal = new DateTime(2026, 2, 12, 10, 0, 0, DateTimeKind.Local);

        var domainEvent = new TestDomainEvent(
            aggregateId: " sale-1 ",
            eventType: " sale.completed ",
            occurredAtUtc: occurredAtLocal);

        Assert.Equal("sale-1", domainEvent.AggregateId);
        Assert.Equal("sale.completed", domainEvent.EventType);
        Assert.Equal(occurredAtLocal.ToUniversalTime(), domainEvent.OccurredAtUtc);
    }

    /// <summary>
    /// Verifies domain-event constructor enforces required field and timestamp-kind rules.
    /// </summary>
    [Fact]
    public void DomainEventConstructor_WhenInvalid_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => new TestDomainEvent(
            aggregateId: " ",
            eventType: "sale.completed",
            occurredAtUtc: DateTime.UtcNow));

        Assert.Throws<ArgumentException>(() => new TestDomainEvent(
            aggregateId: "sale-1",
            eventType: " ",
            occurredAtUtc: DateTime.UtcNow));

        Assert.Throws<ArgumentOutOfRangeException>(() => new TestDomainEvent(
            aggregateId: "sale-1",
            eventType: "sale.completed",
            occurredAtUtc: new DateTime(2026, 2, 12, 10, 0, 0, DateTimeKind.Unspecified)));
    }

    /// <summary>
    /// Lightweight concrete entity used to test <see cref="EntityBase"/> behavior.
    /// </summary>
    private sealed class TestEntity : EntityBase
    {
        public TestEntity(string id, DateTime? createdAtUtc = null)
            : base(id, createdAtUtc)
        {
        }

        public void TouchPublic(DateTime? updatedAtUtc = null)
        {
            Touch(updatedAtUtc);
        }
    }

    /// <summary>
    /// Lightweight concrete event used to test <see cref="DomainEvent"/> behavior.
    /// </summary>
    private sealed record TestDomainEvent : DomainEvent
    {
        public TestDomainEvent(string aggregateId, string eventType, DateTime? occurredAtUtc = null)
            : base(aggregateId, eventType, occurredAtUtc)
        {
        }
    }
}
