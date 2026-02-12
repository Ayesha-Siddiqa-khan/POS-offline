// -----------------------------------------------------------------------------
// File: Infrastructure/MigrationRunnerTests.cs
// Purpose: Validates embedded SQLite migration discovery and idempotent execution.
// Scope: Step 45 migration runner reliability coverage.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Infrastructure.Data;
using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="MigrationRunner"/>.
/// </summary>
public sealed class MigrationRunnerTests
{
    private const string MigrationResourcePrefix = "POS.Infrastructure.Data.Migrations.";

    /// <summary>
    /// Verifies null connection input is rejected.
    /// </summary>
    [Fact]
    public async Task RunPendingMigrationsAsync_WithNullConnection_ShouldThrowArgumentNullException()
    {
        var runner = new MigrationRunner();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => runner.RunPendingMigrationsAsync(connection: null!));
    }

    /// <summary>
    /// Verifies cancellation token is honored before migration execution.
    /// </summary>
    [Fact]
    public async Task RunPendingMigrationsAsync_WithCanceledToken_ShouldThrowOperationCanceledException()
    {
        string directoryPath = CreateTempDirectory();
        string databasePath = Path.Combine(directoryPath, "migration_cancel.db3");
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
            var runner = new MigrationRunner();

            await Assert.ThrowsAsync<OperationCanceledException>(
                () => runner.RunPendingMigrationsAsync(connection, cancellationSource.Token));
        }
        finally
        {
            CleanupDatabaseArtifacts(databasePath);
            CleanupDirectory(directoryPath);
        }
    }

    /// <summary>
    /// Verifies all embedded migrations are applied once and in ascending version order.
    /// </summary>
    [Fact]
    public async Task RunPendingMigrationsAsync_ShouldApplyAllEmbeddedMigrationsInOrder()
    {
        string directoryPath = CreateTempDirectory();
        string databasePath = Path.Combine(directoryPath, "migration_apply.db3");
        SqliteOptions options = new()
        {
            DatabasePath = databasePath
        };

        using var factory = new SqliteConnectionFactory(options);
        try
        {
            SQLiteAsyncConnection connection = await factory.GetConnectionAsync();
            var runner = new MigrationRunner();

            await runner.RunPendingMigrationsAsync(connection);

            List<MigrationRow> appliedRows = await connection.QueryAsync<MigrationRow>(
                "SELECT version AS Version, name AS Name FROM schema_migrations ORDER BY version;");

            long[] expectedVersions = GetExpectedMigrationVersions();
            long[] actualVersions = appliedRows.Select(static row => row.Version).ToArray();

            Assert.NotEmpty(expectedVersions);
            Assert.Equal(expectedVersions, actualVersions);

            // Sanity check that core domain schema was created by migrations.
            int productsTableExists = await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = 'products';");

            Assert.Equal(1, productsTableExists);
        }
        finally
        {
            CleanupDatabaseArtifacts(databasePath);
            CleanupDirectory(directoryPath);
        }
    }

    /// <summary>
    /// Verifies re-running the migration runner does not duplicate history entries.
    /// </summary>
    [Fact]
    public async Task RunPendingMigrationsAsync_WhenRunTwice_ShouldRemainIdempotent()
    {
        string directoryPath = CreateTempDirectory();
        string databasePath = Path.Combine(directoryPath, "migration_idempotent.db3");
        SqliteOptions options = new()
        {
            DatabasePath = databasePath
        };

        using var factory = new SqliteConnectionFactory(options);
        try
        {
            SQLiteAsyncConnection connection = await factory.GetConnectionAsync();
            var runner = new MigrationRunner();

            await runner.RunPendingMigrationsAsync(connection);
            int afterFirstRun = await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM schema_migrations;");

            await runner.RunPendingMigrationsAsync(connection);
            List<MigrationVersionRow> rows = await connection.QueryAsync<MigrationVersionRow>(
                "SELECT version AS Version FROM schema_migrations;");

            int uniqueVersions = rows.Select(static row => row.Version).Distinct().Count();

            Assert.Equal(afterFirstRun, rows.Count);
            Assert.Equal(rows.Count, uniqueVersions);
        }
        finally
        {
            CleanupDatabaseArtifacts(databasePath);
            CleanupDirectory(directoryPath);
        }
    }

    private static long[] GetExpectedMigrationVersions()
    {
        string[] resourceNames = typeof(MigrationRunner).Assembly.GetManifestResourceNames();

        return resourceNames
            .Where(static name =>
                name.StartsWith(MigrationResourcePrefix, StringComparison.Ordinal) &&
                name.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            .Select(static name => name[MigrationResourcePrefix.Length..])
            .Select(static fileName => fileName.Split('_', 2)[0])
            .Select(static versionText => long.Parse(versionText, CultureInfo.InvariantCulture))
            .OrderBy(static version => version)
            .ToArray();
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

    private sealed class MigrationRow
    {
        public long Version { get; init; }

        public string Name { get; init; } = string.Empty;
    }

    private sealed class MigrationVersionRow
    {
        public long Version { get; init; }
    }
}
