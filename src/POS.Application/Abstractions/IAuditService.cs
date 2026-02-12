// -----------------------------------------------------------------------------
// File: Abstractions/IAuditService.cs
// Purpose: Declares audit-log write contracts for privileged operations.
// Scope: Step 17 security/audit infrastructure.
// -----------------------------------------------------------------------------

using POS.Domain.Enums;

namespace POS.Application.Abstractions;

/// <summary>
/// Provides append-only audit log persistence operations.
/// </summary>
public interface IAuditService
{
    /// <summary>
    /// Writes a single immutable audit entry.
    /// </summary>
    /// <param name="request">Audit entry payload.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Persisted audit entry ID.</returns>
    Task<string> WriteAsync(AuditWriteRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Immutable payload for writing audit entries.
/// </summary>
public sealed class AuditWriteRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AuditWriteRequest"/> class.
    /// </summary>
    /// <param name="action">Audit action identifier.</param>
    /// <param name="actorUserId">Optional actor user ID.</param>
    /// <param name="actorRole">Optional actor role.</param>
    /// <param name="entityType">Optional entity type (for example: sale, inventory_movement).</param>
    /// <param name="entityId">Optional entity ID.</param>
    /// <param name="details">Optional structured/plain details payload.</param>
    /// <param name="occurredAtUtc">Optional event timestamp (UTC/local accepted).</param>
    public AuditWriteRequest(
        string action,
        string? actorUserId = null,
        RoleType? actorRole = null,
        string? entityType = null,
        string? entityId = null,
        string? details = null,
        DateTime? occurredAtUtc = null)
    {
        if (string.IsNullOrWhiteSpace(action))
        {
            throw new ArgumentException("Action is required.", nameof(action));
        }

        Action = action.Trim();
        ActorUserId = string.IsNullOrWhiteSpace(actorUserId) ? null : actorUserId.Trim();
        ActorRole = actorRole;
        EntityType = string.IsNullOrWhiteSpace(entityType) ? null : entityType.Trim();
        EntityId = string.IsNullOrWhiteSpace(entityId) ? null : entityId.Trim();
        Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim();
        OccurredAtUtc = EnsureUtc(occurredAtUtc ?? DateTime.UtcNow, nameof(occurredAtUtc));
    }

    /// <summary>
    /// Gets audit action identifier.
    /// </summary>
    public string Action { get; }

    /// <summary>
    /// Gets optional actor user ID.
    /// </summary>
    public string? ActorUserId { get; }

    /// <summary>
    /// Gets optional actor role.
    /// </summary>
    public RoleType? ActorRole { get; }

    /// <summary>
    /// Gets optional entity type.
    /// </summary>
    public string? EntityType { get; }

    /// <summary>
    /// Gets optional entity identifier.
    /// </summary>
    public string? EntityId { get; }

    /// <summary>
    /// Gets optional details payload.
    /// </summary>
    public string? Details { get; }

    /// <summary>
    /// Gets event timestamp in UTC.
    /// </summary>
    public DateTime OccurredAtUtc { get; }

    private static DateTime EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind == DateTimeKind.Unspecified)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Timestamp kind must be UTC or Local.");
        }

        return value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
    }
}

