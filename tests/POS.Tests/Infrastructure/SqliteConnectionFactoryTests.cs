// -----------------------------------------------------------------------------
// File: Infrastructure/SqliteConnectionFactoryTests.cs
// Purpose: Verifies SQLite connection factory lifecycle and guard behaviors.
// Scope: Step 43 data bootstrap reliability coverage.
// -----------------------------------------------------------------------------

using POS.Infrastructure.Data;
using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="SqliteConnectionFactory"/>.
/// </summary>
public sealed class SqliteConnectionFactoryTests
{
    /// <summary>
    /// Verifies constructor rejects null options.
    /// </summary>
    [Fact]
    public void Constructor_WithNullOptions_ShouldThrowArgumentNullException()
    {
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => _ = new SqliteConnectionFactory(options: null!));

        Assert.Equal("options", exception.ParamName);
    }

    /// <summary>
    /// Verifies factory returns the same shared async connection instance across calls.
    /// </summary>
    [Fact]
    public async Task GetConnectionAsync_WhenCalledTwice_ShouldReturnSameConnectionInstance()
    {
        string directoryPath = CreateTempDirectory();
        string databasePath = Path.Combine(directoryPath, "shared.db3");
        SqliteOptions options = new()
        {
            DatabasePath = databasePath
        };

        using var factory = new SqliteConnectionFactory(options);
        try
        {
            SQLiteAsyncConnection first = await factory.GetConnectionAsync();
            SQLiteAsyncConnection second = await factory.GetConnectionAsync();

            // The factory intentionally caches one shared connection for the app process.
            Assert.Same(first, second);
        }
        finally
        {
            CleanupDatabaseArtifacts(databasePath);
            CleanupDirectory(directoryPath);
        }
    }

    /// <summary>
    /// Verifies factory creates missing parent directory before opening a database.
    /// </summary>
    [Fact]
    public async Task GetConnectionAsync_WithMissingParentDirectory_ShouldCreateDirectory()
    {
        string rootDirectory = CreateTempDirectory();
        string nestedDirectory = Path.Combine(rootDirectory, "nested", "db");
        string databasePath = Path.Combine(nestedDirectory, "factory.db3");
        SqliteOptions options = new()
        {
            DatabasePath = databasePath
        };

        using var factory = new SqliteConnectionFactory(options);
        try
        {
            Assert.False(Directory.Exists(nestedDirectory));

            SQLiteAsyncConnection connection = await factory.GetConnectionAsync();
            int value = await connection.ExecuteScalarAsync<int>("SELECT 1;");

            Assert.True(Directory.Exists(nestedDirectory));
            Assert.Equal(1, value);
        }
        finally
        {
            CleanupDatabaseArtifacts(databasePath);
            CleanupDirectory(rootDirectory);
        }
    }

    /// <summary>
    /// Verifies cancelled token is honored before opening connection resources.
    /// </summary>
    [Fact]
    public async Task GetConnectionAsync_WithCanceledToken_ShouldThrowOperationCanceledException()
    {
        string directoryPath = CreateTempDirectory();
        string databasePath = Path.Combine(directoryPath, "cancel.db3");
        SqliteOptions options = new()
        {
            DatabasePath = databasePath
        };

        using var factory = new SqliteConnectionFactory(options);
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        try
        {
            await Assert.ThrowsAsync<OperationCanceledException>(
                () => factory.GetConnectionAsync(cancellationSource.Token));
        }
        finally
        {
            CleanupDatabaseArtifacts(databasePath);
            CleanupDirectory(directoryPath);
        }
    }

    /// <summary>
    /// Verifies disposed factory no longer serves connections.
    /// </summary>
    [Fact]
    public async Task GetConnectionAsync_AfterDispose_ShouldThrowObjectDisposedException()
    {
        string directoryPath = CreateTempDirectory();
        string databasePath = Path.Combine(directoryPath, "disposed.db3");
        SqliteOptions options = new()
        {
            DatabasePath = databasePath
        };

        var factory = new SqliteConnectionFactory(options);
        try
        {
            _ = await factory.GetConnectionAsync();
            factory.Dispose();

            await Assert.ThrowsAsync<ObjectDisposedException>(() => factory.GetConnectionAsync());

            // Ensure Dispose remains idempotent when called repeatedly.
            factory.Dispose();
        }
        finally
        {
            factory.Dispose();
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
