// -----------------------------------------------------------------------------
// File: Infrastructure/SqlPragmasTests.cs
// Purpose: Verifies baseline SQLite PRAGMA configuration behavior.
// Scope: Step 44 database startup reliability coverage.
// -----------------------------------------------------------------------------

using POS.Infrastructure.Data;
using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="SqlPragmas"/>.
/// </summary>
public sealed class SqlPragmasTests
{
    /// <summary>
    /// Verifies null connection input is rejected.
    /// </summary>
    [Fact]
    public async Task ApplyDefaultsAsync_WithNullConnection_ShouldThrowArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => SqlPragmas.ApplyDefaultsAsync(connection: null!));
    }

    /// <summary>
    /// Verifies cancellation is honored before executing PRAGMA statements.
    /// </summary>
    [Fact]
    public async Task ApplyDefaultsAsync_WithCanceledToken_ShouldThrowOperationCanceledException()
    {
        string directoryPath = CreateTempDirectory();
        string databasePath = Path.Combine(directoryPath, "pragmas_cancel.db3");
        SqliteOptions options = new()
        {
            DatabasePath = databasePath
        };

        using var factory = new SqliteConnectionFactory(options);
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        try
        {
            SQLiteAsyncConnection connection = await factory.GetConnectionAsync();
            await Assert.ThrowsAsync<OperationCanceledException>(
                () => SqlPragmas.ApplyDefaultsAsync(connection, cancellationSource.Token));
        }
        finally
        {
            CleanupDatabaseArtifacts(databasePath);
            CleanupDirectory(directoryPath);
        }
    }

    /// <summary>
    /// Verifies baseline PRAGMAs are applied for foreign keys, journaling, sync mode, and busy timeout.
    /// </summary>
    [Fact]
    public async Task ApplyDefaultsAsync_ShouldApplyExpectedPragmas()
    {
        string directoryPath = CreateTempDirectory();
        string databasePath = Path.Combine(directoryPath, "pragmas_apply.db3");
        SqliteOptions options = new()
        {
            DatabasePath = databasePath
        };

        using var factory = new SqliteConnectionFactory(options);
        try
        {
            SQLiteAsyncConnection connection = await factory.GetConnectionAsync();
            await SqlPragmas.ApplyDefaultsAsync(connection);

            int foreignKeys = await connection.ExecuteScalarAsync<int>("PRAGMA foreign_keys;");
            string journalMode = await connection.ExecuteScalarAsync<string>("PRAGMA journal_mode;");
            int synchronous = await connection.ExecuteScalarAsync<int>("PRAGMA synchronous;");
            int busyTimeout = await connection.ExecuteScalarAsync<int>("PRAGMA busy_timeout;");

            Assert.Equal(1, foreignKeys);
            Assert.Equal("wal", journalMode, ignoreCase: true);
            Assert.Equal(1, synchronous);
            Assert.Equal(5000, busyTimeout);
        }
        finally
        {
            CleanupDatabaseArtifacts(databasePath);
            CleanupDirectory(directoryPath);
        }
    }

    private static string CreateTempDirectory()
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            "pos-offline-tests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(path);
        return path;
    }

    private static void CleanupDatabaseArtifacts(string databasePath)
    {
        string[] filePaths =
        {
            databasePath,
            $"{databasePath}-wal",
            $"{databasePath}-shm"
        };

        foreach (string path in filePaths)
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
                // Cleanup should never mask assertion failures.
            }
        }
    }

    private static void CleanupDirectory(string directoryPath)
    {
        try
        {
            if (Directory.Exists(directoryPath))
            {
                Directory.Delete(directoryPath, recursive: true);
            }
        }
        catch
        {
            // Cleanup should never mask assertion failures.
        }
    }
}
