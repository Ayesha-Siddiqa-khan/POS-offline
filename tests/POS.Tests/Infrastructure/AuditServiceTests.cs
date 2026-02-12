// -----------------------------------------------------------------------------
// File: Infrastructure/AuditServiceTests.cs
// Purpose: Validates SQLite-backed audit log writer behavior.
// Scope: Step 17 security/audit infrastructure tests.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;
using POS.Domain.Enums;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="AuditService"/>.
/// </summary>
public sealed class AuditServiceTests
{
    /// <summary>
    /// Verifies audit entries persist with actor/entity metadata.
    /// </summary>
    [Fact]
    public async Task WriteAsync_ShouldPersistAuditEntry()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var service = new AuditService(database.ConnectionFactory);
        var connection = await database.GetConnectionAsync();

        DateTime occurredAtUtc = DateTime.UtcNow;
        string auditId = await service.WriteAsync(
            new AuditWriteRequest(
                action: "inventory.adjustment",
                actorUserId: "user-manager-1",
                actorRole: RoleType.Manager,
                entityType: "inventory_movement",
                entityId: "movement-1",
                details: "delta=-2;reason=shrink",
                occurredAtUtc: occurredAtUtc));

        Assert.False(string.IsNullOrWhiteSpace(auditId));

        List<AuditLogRow> rows = await connection.QueryAsync<AuditLogRow>(
            @"SELECT
                  id AS Id,
                  action AS Action,
                  actor_user_id AS ActorUserId,
                  actor_role AS ActorRole,
                  entity_type AS EntityType,
                  entity_id AS EntityId,
                  details AS Details
              FROM audit_logs
             WHERE id = ?;",
            auditId);

        Assert.Single(rows);
        AuditLogRow row = rows[0];
        Assert.Equal("inventory.adjustment", row.Action);
        Assert.Equal("user-manager-1", row.ActorUserId);
        Assert.Equal((int)RoleType.Manager, row.ActorRole);
        Assert.Equal("inventory_movement", row.EntityType);
        Assert.Equal("movement-1", row.EntityId);
        Assert.Equal("delta=-2;reason=shrink", row.Details);
    }

    private sealed class AuditLogRow
    {
        public string Id { get; init; } = string.Empty;
        public string Action { get; init; } = string.Empty;
        public string? ActorUserId { get; init; }
        public int? ActorRole { get; init; }
        public string? EntityType { get; init; }
        public string? EntityId { get; init; }
        public string? Details { get; init; }
    }
}
