// -----------------------------------------------------------------------------
// File: Data/DatabaseInitializer.cs
// Purpose: Coordinates startup SQLite connection, PRAGMAs, and migrations.
// Scope: Step 5 infrastructure startup bootstrap.
// -----------------------------------------------------------------------------

namespace POS.Infrastructure.Data;

/// <summary>
/// One-time startup initializer for local SQLite database state.
/// </summary>
public sealed class DatabaseInitializer : IDatabaseInitializer, IDisposable
{
    private readonly ISqliteConnectionFactory _connectionFactory;
    private readonly IMigrationRunner _migrationRunner;
    private readonly SemaphoreSlim _initializeLock = new(1, 1);
    private bool _initialized;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseInitializer"/> class.
    /// </summary>
    /// <param name="connectionFactory">Factory used to obtain SQLite connection.</param>
    /// <param name="migrationRunner">Migration runner used to apply pending schema updates.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="connectionFactory"/> or <paramref name="migrationRunner"/> is <see langword="null"/>.
    /// </exception>
    public DatabaseInitializer(
        ISqliteConnectionFactory connectionFactory,
        IMigrationRunner migrationRunner)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _migrationRunner = migrationRunner ?? throw new ArgumentNullException(nameof(migrationRunner));
    }

    /// <inheritdoc />
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();

        if (_initialized)
        {
            return;
        }

        await _initializeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_initialized)
            {
                return;
            }

            SQLite.SQLiteAsyncConnection connection = await _connectionFactory
                .GetConnectionAsync(cancellationToken)
                .ConfigureAwait(false);

            await SqlPragmas.ApplyDefaultsAsync(connection, cancellationToken).ConfigureAwait(false);
            await _migrationRunner.RunPendingMigrationsAsync(connection, cancellationToken).ConfigureAwait(false);

            _initialized = true;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("SQLite database initialization failed.", ex);
        }
        finally
        {
            _initializeLock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _initializeLock.Dispose();
        _disposed = true;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(DatabaseInitializer));
        }
    }
}
