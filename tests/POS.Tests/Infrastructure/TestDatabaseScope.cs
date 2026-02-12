// -----------------------------------------------------------------------------
// File: Infrastructure/TestDatabaseScope.cs
// Purpose: Shared temporary SQLite test database lifecycle helper.
// Scope: Test-only utility for infrastructure integration tests.
// -----------------------------------------------------------------------------

using POS.Infrastructure.Data;
using SQLite;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Owns a temporary SQLite database path/factory for a single test scope.
/// </summary>
public sealed class TestDatabaseScope : IAsyncDisposable
{
    private readonly string _directoryPath;

    private TestDatabaseScope(
        string directoryPath,
        string databasePath,
        SqliteConnectionFactory connectionFactory)
    {
        _directoryPath = directoryPath;
        DatabasePath = databasePath;
        ConnectionFactory = connectionFactory;
    }

    /// <summary>
    /// Gets absolute path to the temporary database file.
    /// </summary>
    public string DatabasePath { get; }

    /// <summary>
    /// Gets connection factory bound to this temporary database.
    /// </summary>
    public SqliteConnectionFactory ConnectionFactory { get; }

    /// <summary>
    /// Creates and initializes a temporary SQLite database.
    /// </summary>
    /// <returns>Initialized test database scope.</returns>
    public static async Task<TestDatabaseScope> CreateAsync()
    {
        string directoryPath = Path.Combine(
            Path.GetTempPath(),
            "pos-offline-tests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(directoryPath);
        string databasePath = Path.Combine(directoryPath, "test.db3");

        SqliteOptions options = new()
        {
            DatabasePath = databasePath
        };

        SqliteConnectionFactory connectionFactory = new(options);
        using DatabaseInitializer initializer = new(connectionFactory, new MigrationRunner());
        await initializer.InitializeAsync().ConfigureAwait(false);

        return new TestDatabaseScope(directoryPath, databasePath, connectionFactory);
    }

    /// <summary>
    /// Returns an open async connection for direct SQL setup/assertions.
    /// </summary>
    /// <returns>SQLite async connection instance.</returns>
    public Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        return ConnectionFactory.GetConnectionAsync();
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        ConnectionFactory.Dispose();
        SafeDelete(DatabasePath);
        SafeDelete($"{DatabasePath}-wal");
        SafeDelete($"{DatabasePath}-shm");

        try
        {
            if (Directory.Exists(_directoryPath))
            {
                Directory.Delete(_directoryPath, recursive: true);
            }
        }
        catch
        {
            // Suppress cleanup failures in tests.
        }

        return ValueTask.CompletedTask;
    }

    private static void SafeDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Suppress cleanup failures in tests.
        }
    }
}
