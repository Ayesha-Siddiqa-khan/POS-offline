// -----------------------------------------------------------------------------
// File: Common/EntityBase.cs
// Purpose: Provides a shared base type for domain entities.
// Scope: Step 3 domain modeling foundation with ID and timestamp guards.
// -----------------------------------------------------------------------------

namespace POS.Domain.Common;

/// <summary>
/// Base class for domain entities with stable IDs and lifecycle timestamps.
/// </summary>
public abstract class EntityBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="EntityBase"/> class.
    /// </summary>
    /// <param name="id">Stable entity identifier for offline/sync-ready usage.</param>
    /// <param name="createdAtUtc">Optional creation timestamp in UTC.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="id"/> is blank.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when timestamp kind is unspecified.</exception>
    protected EntityBase(string id, DateTime? createdAtUtc = null)
    {
        Id = EnsureRequiredText(id, nameof(id));

        CreatedAtUtc = EnsureUtc(createdAtUtc ?? DateTime.UtcNow, nameof(createdAtUtc));
        UpdatedAtUtc = CreatedAtUtc;
    }

    /// <summary>
    /// Gets the stable entity identifier.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the UTC timestamp when the entity was created.
    /// </summary>
    public DateTime CreatedAtUtc { get; }

    /// <summary>
    /// Gets the UTC timestamp when the entity was last changed.
    /// </summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>
    /// Updates <see cref="UpdatedAtUtc"/> after a domain mutation.
    /// </summary>
    /// <param name="updatedAtUtc">Optional UTC timestamp override.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when timestamp kind is unspecified.</exception>
    protected void Touch(DateTime? updatedAtUtc = null)
    {
        UpdatedAtUtc = EnsureUtc(updatedAtUtc ?? DateTime.UtcNow, nameof(updatedAtUtc));
    }

    /// <summary>
    /// Validates required text inputs.
    /// </summary>
    /// <param name="value">Input string value.</param>
    /// <param name="parameterName">Caller parameter name.</param>
    /// <returns>Trimmed text when valid.</returns>
    /// <exception cref="ArgumentException">Thrown when value is null or whitespace.</exception>
    protected static string EnsureRequiredText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        return value.Trim();
    }

    /// <summary>
    /// Ensures a timestamp is UTC or convertible to UTC.
    /// </summary>
    /// <param name="value">Timestamp value to validate.</param>
    /// <param name="parameterName">Caller parameter name.</param>
    /// <returns>UTC timestamp.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when kind is <see cref="DateTimeKind.Unspecified"/>.</exception>
    protected static DateTime EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind == DateTimeKind.Unspecified)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Timestamp kind must be UTC or Local.");
        }

        return value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
    }
}