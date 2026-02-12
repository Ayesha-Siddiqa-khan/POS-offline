// -----------------------------------------------------------------------------
// File: Data/SqlPragmas.cs
// Purpose: Applies baseline SQLite PRAGMA settings for reliability/performance.
// Scope: Step 5 database startup initialization.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data;

/// <summary>
/// Provides startup PRAGMAs for SQLite database sessions.
/// </summary>
public static class SqlPragmas
{
    /// <summary>
    /// Applies baseline startup PRAGMAs to a SQLite connection.
    /// </summary>
    /// <param name="connection">Connection to configure.</param>
    /// <param name="cancellationToken">Cancellation token for startup operations.</param>
    /// <returns>An awaitable task.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="connection"/> is <see langword="null"/>.</exception>
    public static async Task ApplyDefaultsAsync(
        SQLiteAsyncConnection connection,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        cancellationToken.ThrowIfCancellationRequested();

        // ExecuteScalarAsync is used because some PRAGMAs return a value and can fail with ExecuteAsync.
        _ = await connection.ExecuteScalarAsync<string>("PRAGMA foreign_keys = ON;").ConfigureAwait(false);
        _ = await connection.ExecuteScalarAsync<string>("PRAGMA journal_mode = WAL;").ConfigureAwait(false);
        _ = await connection.ExecuteScalarAsync<string>("PRAGMA synchronous = NORMAL;").ConfigureAwait(false);
        _ = await connection.ExecuteScalarAsync<string>("PRAGMA busy_timeout = 5000;").ConfigureAwait(false);
    }
}
