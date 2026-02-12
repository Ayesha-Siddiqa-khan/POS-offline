// -----------------------------------------------------------------------------
// File: Data/SqliteConnectionFactory.cs
// Purpose: Provides a lazily initialized shared SQLite async connection.
// Scope: Step 5 infrastructure data bootstrap.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data;

/// <summary>
/// Default implementation that manages a shared SQLite async connection.
/// </summary>
public sealed class SqliteConnectionFactory : ISqliteConnectionFactory, IDisposable
{
    private readonly SqliteOptions _options;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="SqliteConnectionFactory"/> class.
    /// </summary>
    /// <param name="options">SQLite configuration options.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <see langword="null"/>.</exception>
    public SqliteConnectionFactory(SqliteOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _options.Validate();
    }

    /// <inheritdoc />
    public async Task<SQLiteAsyncConnection> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ThrowIfDisposed();

        if (_connection is not null)
        {
            return _connection;
        }

        await _connectionLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_connection is not null)
            {
                return _connection;
            }

            EnsureDirectoryExists(_options.DatabasePath);

            // Required by sqlite-net-pcl so bundled native SQLite provider is loaded.
            SQLitePCL.Batteries_V2.Init();

            _connection = new SQLiteAsyncConnection(
                _options.DatabasePath,
                _options.OpenFlags,
                _options.StoreDateTimeAsTicks);

            return _connection;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _connectionLock.Dispose();
        _disposed = true;
    }

    private static void EnsureDirectoryExists(string databasePath)
    {
        string? directory = Path.GetDirectoryName(databasePath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            return;
        }

        Directory.CreateDirectory(directory);
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(nameof(SqliteConnectionFactory));
        }
    }
}
