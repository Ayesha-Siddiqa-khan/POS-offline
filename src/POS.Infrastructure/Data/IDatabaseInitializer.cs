// -----------------------------------------------------------------------------
// File: Data/IDatabaseInitializer.cs
// Purpose: Contract for one-time SQLite startup initialization.
// Scope: Step 5 infrastructure startup bootstrap.
// -----------------------------------------------------------------------------

namespace POS.Infrastructure.Data;

/// <summary>
/// Ensures the local SQLite database is ready for use.
/// </summary>
public interface IDatabaseInitializer
{
    /// <summary>
    /// Initializes database connection state and applies pending migrations.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token for startup operations.</param>
    /// <returns>An awaitable task.</returns>
    Task InitializeAsync(CancellationToken cancellationToken = default);
}
