// -----------------------------------------------------------------------------
// File: Data/ISqliteConnectionFactory.cs
// Purpose: Contract for creating/retrieving the shared SQLite async connection.
// Scope: Step 5 infrastructure data bootstrap.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data;

/// <summary>
/// Creates and returns an initialized SQLite async connection.
/// </summary>
public interface ISqliteConnectionFactory
{
    /// <summary>
    /// Gets the shared SQLite async connection for the process.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token for startup operations.</param>
    /// <returns>A ready-to-use <see cref="SQLiteAsyncConnection"/> instance.</returns>
    Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default);
}
