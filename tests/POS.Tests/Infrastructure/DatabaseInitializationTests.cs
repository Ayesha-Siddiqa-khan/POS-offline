// -----------------------------------------------------------------------------
// File: Infrastructure/DatabaseInitializationTests.cs
// Purpose: Validates SQLite initialization applies embedded migrations.
// Scope: Step 6 schema bootstrap verification.
// -----------------------------------------------------------------------------

using POS.Infrastructure.Data;
using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Integration-style tests for SQLite database initialization behavior.
/// </summary>
public sealed class DatabaseInitializationTests
{
    /// <summary>
    /// Verifies that initializer creates schema objects and records migration history.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldCreateCoreTablesAndMigrationRecord()
    {
        string tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "pos-offline-tests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(tempDirectory);
        string databasePath = Path.Combine(tempDirectory, "init_test.db3");

        SqliteOptions options = new()
        {
            DatabasePath = databasePath
        };

        using SqliteConnectionFactory connectionFactory = new(options);
        using DatabaseInitializer initializer = new(connectionFactory, new MigrationRunner());

        try
        {
            await initializer.InitializeAsync();
            SQLiteAsyncConnection connection = await connectionFactory.GetConnectionAsync();

            List<TableNameRow> tables = await connection.QueryAsync<TableNameRow>(
                "SELECT name AS Name FROM sqlite_master WHERE type = 'table';");

            HashSet<string> tableNames = tables
                .Select(static table => table.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            Assert.Contains("schema_migrations", tableNames);
            Assert.Contains("products", tableNames);
            Assert.Contains("sales", tableNames);
            Assert.Contains("inventory_movements", tableNames);
            Assert.Contains("audit_logs", tableNames);

            int appliedCount = await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM schema_migrations;");

            Assert.True(appliedCount >= 1);

            int defaultUserCount = await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM users WHERE username IN ('demo_manager', 'demo_cashier');");

            Assert.Equal(2, defaultUserCount);

            int demoProductCount = await connection.ExecuteScalarAsync<int>(
                "SELECT COUNT(*) FROM products WHERE sku IN ('DEMO-COLA', 'DEMO-CHIPS');");

            Assert.Equal(2, demoProductCount);
        }
        finally
        {
            SafeDeleteDatabaseFiles(databasePath);
            SafeDeleteDirectory(tempDirectory);
        }
    }

    private static void SafeDeleteDatabaseFiles(string databasePath)
    {
        string[] paths =
        {
            databasePath,
            $"{databasePath}-wal",
            $"{databasePath}-shm"
        };

        foreach (string path in paths)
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
                // Cleanup failure should not hide test result.
            }
        }
    }

    private static void SafeDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Cleanup failure should not hide test result.
        }
    }

    private sealed class TableNameRow
    {
        public string Name { get; init; } = string.Empty;
    }
}
