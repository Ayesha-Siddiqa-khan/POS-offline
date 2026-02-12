// -----------------------------------------------------------------------------
// File: Abstractions/IDatabaseBackupService.cs
// Purpose: Declares local SQLite backup contracts.
// Scope: Step 24 local offline backup support.
// -----------------------------------------------------------------------------

namespace POS.Application.Abstractions;

/// <summary>
/// Provides local backup/export operations for offline database files.
/// </summary>
public interface IDatabaseBackupService
{
    /// <summary>
    /// Creates a local backup copy of the SQLite database files.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Backup metadata describing created files and location.</returns>
    Task<DatabaseBackupResult> CreateBackupAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Metadata describing a created local database backup.
/// </summary>
public sealed record DatabaseBackupResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseBackupResult"/> class.
    /// </summary>
    /// <param name="backupDirectory">Absolute backup directory path.</param>
    /// <param name="databaseFilePath">Absolute copied database file path.</param>
    /// <param name="copiedFiles">Absolute copied file paths.</param>
    /// <param name="createdAtUtc">UTC backup timestamp.</param>
    public DatabaseBackupResult(
        string backupDirectory,
        string databaseFilePath,
        IReadOnlyList<string> copiedFiles,
        DateTime createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(backupDirectory))
        {
            throw new ArgumentException("Backup directory path is required.", nameof(backupDirectory));
        }

        if (string.IsNullOrWhiteSpace(databaseFilePath))
        {
            throw new ArgumentException("Database file path is required.", nameof(databaseFilePath));
        }

        BackupDirectory = backupDirectory.Trim();
        DatabaseFilePath = databaseFilePath.Trim();
        CopiedFiles = copiedFiles ?? throw new ArgumentNullException(nameof(copiedFiles));
        CreatedAtUtc = createdAtUtc.Kind == DateTimeKind.Utc ? createdAtUtc : createdAtUtc.ToUniversalTime();
    }

    /// <summary>
    /// Gets absolute backup directory path.
    /// </summary>
    public string BackupDirectory { get; }

    /// <summary>
    /// Gets absolute copied database file path.
    /// </summary>
    public string DatabaseFilePath { get; }

    /// <summary>
    /// Gets copied backup file paths.
    /// </summary>
    public IReadOnlyList<string> CopiedFiles { get; }

    /// <summary>
    /// Gets backup completion timestamp in UTC.
    /// </summary>
    public DateTime CreatedAtUtc { get; }
}

