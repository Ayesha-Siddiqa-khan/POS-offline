// -----------------------------------------------------------------------------
// File: Data/IMigrationRunner.cs
// Purpose: Contract for applying pending SQL schema migrations.
// Scope: Step 5 database migration bootstrap.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data;

/// <summary>
/// Applies pending SQL migrations to the local SQLite database.
/// </summary>
public interface IMigrationRunner
{
    /// <summary>
    /// Applies pending schema migrations.
    /// </summary>
    /// <param name="connection">The SQLite connection to migrate.</param>
    /// <param name="cancellationToken">Cancellation token for migration operations.</param>
    /// <returns>An awaitable task.</returns>
    Task RunPendingMigrationsAsync(
        SQLiteAsyncConnection connection,
        CancellationToken cancellationToken = default);
}
