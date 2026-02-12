// -----------------------------------------------------------------------------
// File: Services/AuditService.cs
// Purpose: SQLite-backed append-only audit log writer.
// Scope: Step 17 security/audit infrastructure.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Application.Abstractions;
using POS.Infrastructure.Data;

namespace POS.Infrastructure.Services;

/// <summary>
/// Persists immutable audit rows into local SQLite storage.
/// </summary>
public sealed class AuditService : IAuditService
{
    private readonly ISqliteConnectionFactory _connectionFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuditService"/> class.
    /// </summary>
    /// <param name="connectionFactory">SQLite connection factory.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="connectionFactory"/> is <see langword="null"/>.</exception>
    public AuditService(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    /// <inheritdoc />
    public async Task<string> WriteAsync(AuditWriteRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        string auditId = Guid.NewGuid().ToString("N");
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(
            @"INSERT INTO audit_logs (
                  id, action, actor_user_id, actor_role, entity_type, entity_id, details, occurred_at_utc, created_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);",
            auditId,
            request.Action,
            request.ActorUserId,
            request.ActorRole.HasValue ? (int)request.ActorRole.Value : null,
            request.EntityType,
            request.EntityId,
            request.Details,
            request.OccurredAtUtc.ToString("O", CultureInfo.InvariantCulture),
            now).ConfigureAwait(false);

        return auditId;
    }
}

