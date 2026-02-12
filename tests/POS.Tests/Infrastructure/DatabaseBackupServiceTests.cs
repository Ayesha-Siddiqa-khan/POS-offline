// -----------------------------------------------------------------------------
// File: Infrastructure/DatabaseBackupServiceTests.cs
// Purpose: Validates local SQLite backup/export behavior.
// Scope: Step 24 backup infrastructure tests.
// -----------------------------------------------------------------------------

using POS.Infrastructure.Data;
using POS.Infrastructure.Services;
using POS.Application.Abstractions;
using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="DatabaseBackupService"/>.
/// </summary>
public sealed class DatabaseBackupServiceTests
{
    /// <summary>
    /// Verifies backup creates a timestamped folder and copies database file.
    /// </summary>
    [Fact]
    public async Task CreateBackupAsync_ShouldCopyDatabaseFilesToBackupFolder()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        int migrationCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM schema_migrations;");
        Assert.True(migrationCount > 0);

        SqliteOptions options = new()
        {
            DatabasePath = database.DatabasePath
        };

        var service = new DatabaseBackupService(database.ConnectionFactory, options);
        DatabaseBackupResult result = await service.CreateBackupAsync();

        Assert.True(Directory.Exists(result.BackupDirectory));
        Assert.True(File.Exists(result.DatabaseFilePath));
        Assert.NotEmpty(result.CopiedFiles);

        string backedUpDbFile = Path.Combine(result.BackupDirectory, Path.GetFileName(database.DatabasePath));
        Assert.Contains(backedUpDbFile, result.CopiedFiles, StringComparer.OrdinalIgnoreCase);

        SQLiteAsyncConnection backupConnection = new(
            new SQLiteConnectionString(
                backedUpDbFile,
                SQLiteOpenFlags.ReadOnly | SQLiteOpenFlags.SharedCache,
                storeDateTimeAsTicks: true));

        int backupMigrationCount = await backupConnection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM schema_migrations;");
        Assert.Equal(migrationCount, backupMigrationCount);
    }
}
