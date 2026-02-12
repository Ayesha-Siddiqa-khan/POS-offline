// -----------------------------------------------------------------------------
// File: Services/DatabaseBackupService.cs
// Purpose: Creates local SQLite backup copies for offline disaster recovery.
// Scope: Step 24 local backup infrastructure.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Application.Abstractions;
using POS.Infrastructure.Data;
using SQLite;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides local filesystem backup/export for SQLite DB files.
/// </summary>
public sealed class DatabaseBackupService : IDatabaseBackupService
{
    private readonly ISqliteConnectionFactory _connectionFactory;
    private readonly SqliteOptions _sqliteOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseBackupService"/> class.
    /// </summary>
    /// <param name="connectionFactory">SQLite connection factory.</param>
    /// <param name="sqliteOptions">SQLite options containing database path.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when required dependencies are <see langword="null"/>.
    /// </exception>
    public DatabaseBackupService(ISqliteConnectionFactory connectionFactory, SqliteOptions sqliteOptions)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        _sqliteOptions = sqliteOptions ?? throw new ArgumentNullException(nameof(sqliteOptions));
        _sqliteOptions.Validate();
    }

    /// <inheritdoc />
    public async Task<DatabaseBackupResult> CreateBackupAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string sourceDatabasePath = Path.GetFullPath(_sqliteOptions.DatabasePath);
        if (!File.Exists(sourceDatabasePath))
        {
            throw new FileNotFoundException("SQLite database file was not found.", sourceDatabasePath);
        }

        // Ensure WAL pages are checkpointed so copied DB is as complete as possible.
        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _ = await connection.ExecuteScalarAsync<int>("PRAGMA wal_checkpoint(FULL);").ConfigureAwait(false);
        }
        catch (SQLiteException ex) when (string.Equals(ex.Message, "not an error", StringComparison.OrdinalIgnoreCase))
        {
            // Some SQLite provider combinations surface checkpoint success as "not an error".
        }

        string? databaseDirectory = Path.GetDirectoryName(sourceDatabasePath);
        if (string.IsNullOrWhiteSpace(databaseDirectory))
        {
            throw new InvalidOperationException("Unable to resolve source database directory.");
        }

        string backupsRoot = Path.Combine(databaseDirectory, "backups");
        Directory.CreateDirectory(backupsRoot);

        DateTime nowUtc = DateTime.UtcNow;
        string backupFolderName = $"backup_{nowUtc.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)}";
        string backupDirectory = Path.Combine(backupsRoot, backupFolderName);
        Directory.CreateDirectory(backupDirectory);

        string[] sourceCandidates =
        [
            sourceDatabasePath,
            $"{sourceDatabasePath}-wal",
            $"{sourceDatabasePath}-shm"
        ];

        List<string> copiedFiles = new();
        foreach (string sourcePath in sourceCandidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!File.Exists(sourcePath))
            {
                continue;
            }

            string destinationPath = Path.Combine(backupDirectory, Path.GetFileName(sourcePath));
            File.Copy(sourcePath, destinationPath, overwrite: false);
            copiedFiles.Add(destinationPath);
        }

        if (copiedFiles.Count == 0)
        {
            throw new InvalidOperationException("No database files were copied to backup.");
        }

        string databaseFilePath = copiedFiles.First(path =>
            string.Equals(Path.GetFileName(path), Path.GetFileName(sourceDatabasePath), StringComparison.OrdinalIgnoreCase));

        return new DatabaseBackupResult(
            backupDirectory,
            databaseFilePath,
            copiedFiles,
            nowUtc);
    }
}
