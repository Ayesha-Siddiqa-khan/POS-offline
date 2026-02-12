// -----------------------------------------------------------------------------
// File: Data/SqliteOptions.cs
// Purpose: Defines configurable SQLite connection settings for infrastructure.
// Scope: Step 5 startup/database bootstrap configuration.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data;

/// <summary>
/// Configuration values used when opening the local SQLite database.
/// </summary>
public sealed class SqliteOptions
{
    /// <summary>
    /// Default database file name used by the app.
    /// </summary>
    public const string DefaultDatabaseFileName = "pos_offline.db3";

    /// <summary>
    /// Gets or sets the absolute or relative path to the SQLite database file.
    /// </summary>
    public string DatabasePath { get; set; } = DefaultDatabaseFileName;

    /// <summary>
    /// Gets or sets SQLite open flags used when creating the connection.
    /// </summary>
    public SQLiteOpenFlags OpenFlags { get; set; } =
        SQLiteOpenFlags.ReadWrite |
        SQLiteOpenFlags.Create |
        SQLiteOpenFlags.FullMutex |
        SQLiteOpenFlags.SharedCache;

    /// <summary>
    /// Gets or sets a value indicating whether DateTime values are stored as ticks.
    /// </summary>
    public bool StoreDateTimeAsTicks { get; set; } = true;

    /// <summary>
    /// Validates configured options before connection creation.
    /// </summary>
    /// <exception cref="InvalidOperationException">Thrown when the database path is missing or invalid.</exception>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(DatabasePath))
        {
            throw new InvalidOperationException("SQLite database path must be configured.");
        }

        try
        {
            _ = Path.GetFullPath(DatabasePath);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("SQLite database path is invalid.", ex);
        }
    }
}
