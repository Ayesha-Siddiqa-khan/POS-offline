// -----------------------------------------------------------------------------
// File: Data/MigrationRunner.cs
// Purpose: Loads embedded SQL migration scripts and applies pending versions.
// Scope: Step 5 database migration bootstrap.
// -----------------------------------------------------------------------------

using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using SQLite;

namespace POS.Infrastructure.Data;

/// <summary>
/// Default SQLite migration runner using embedded SQL scripts.
/// </summary>
public sealed class MigrationRunner : IMigrationRunner
{
    private const string MigrationsTableName = "schema_migrations";
    private const string MigrationResourcePrefix = "POS.Infrastructure.Data.Migrations.";
    private static readonly Regex MigrationFilePattern = new(@"^(?<version>\d+)_.*\.sql$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    /// <inheritdoc />
    public async Task RunPendingMigrationsAsync(
        SQLiteAsyncConnection connection,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connection);
        cancellationToken.ThrowIfCancellationRequested();

        await EnsureMigrationTableAsync(connection).ConfigureAwait(false);

        IReadOnlyList<SqlMigration> allMigrations = LoadMigrations();
        if (allMigrations.Count == 0)
        {
            return;
        }

        HashSet<long> appliedVersions = await LoadAppliedVersionsAsync(connection).ConfigureAwait(false);

        foreach (SqlMigration migration in allMigrations)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (appliedVersions.Contains(migration.Version))
            {
                continue;
            }

            await ApplyMigrationAsync(connection, migration).ConfigureAwait(false);
        }
    }

    private static async Task EnsureMigrationTableAsync(SQLiteAsyncConnection connection)
    {
        string sql = $@"
CREATE TABLE IF NOT EXISTS {MigrationsTableName} (
    version INTEGER NOT NULL PRIMARY KEY,
    name TEXT NOT NULL,
    applied_utc TEXT NOT NULL
);";

        await connection.ExecuteAsync(sql).ConfigureAwait(false);
    }

    private static async Task<HashSet<long>> LoadAppliedVersionsAsync(SQLiteAsyncConnection connection)
    {
        List<AppliedMigrationRow> rows = await connection.QueryAsync<AppliedMigrationRow>(
            $"SELECT version AS Version FROM {MigrationsTableName};").ConfigureAwait(false);

        return rows.Select(static row => row.Version).ToHashSet();
    }

    private static async Task ApplyMigrationAsync(SQLiteAsyncConnection connection, SqlMigration migration)
    {
        await connection.RunInTransactionAsync(db =>
        {
            foreach (string statement in SplitSqlStatements(migration.Script))
            {
                db.Execute(statement);
            }

            db.Execute(
                $"INSERT INTO {MigrationsTableName} (version, name, applied_utc) VALUES (?, ?, ?);",
                migration.Version,
                migration.Name,
                DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        }).ConfigureAwait(false);
    }

    private static IReadOnlyList<SqlMigration> LoadMigrations()
    {
        Assembly assembly = typeof(MigrationRunner).Assembly;
        string[] resourceNames = assembly.GetManifestResourceNames();

        List<SqlMigration> migrations = [];

        foreach (string resourceName in resourceNames)
        {
            if (!resourceName.StartsWith(MigrationResourcePrefix, StringComparison.Ordinal))
            {
                continue;
            }

            string fileName = resourceName[MigrationResourcePrefix.Length..];
            if (!fileName.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            long version = ParseVersion(fileName);
            string script = ReadScriptText(assembly, resourceName);
            if (string.IsNullOrWhiteSpace(script))
            {
                continue;
            }

            migrations.Add(new SqlMigration(version, fileName, script));
        }

        List<SqlMigration> ordered = migrations
            .OrderBy(static migration => migration.Version)
            .ToList();

        EnsureNoDuplicateVersions(ordered);
        return ordered;
    }

    private static long ParseVersion(string fileName)
    {
        Match match = MigrationFilePattern.Match(fileName);
        if (!match.Success)
        {
            throw new InvalidOperationException(
                $"Invalid migration name '{fileName}'. Expected format: 0001_description.sql");
        }

        return long.Parse(match.Groups["version"].Value, CultureInfo.InvariantCulture);
    }

    private static string ReadScriptText(Assembly assembly, string resourceName)
    {
        using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            throw new InvalidOperationException(
                $"Unable to load migration resource '{resourceName}'.");
        }

        using StreamReader reader = new(stream);
        return reader.ReadToEnd();
    }

    private static void EnsureNoDuplicateVersions(IEnumerable<SqlMigration> migrations)
    {
        long? previousVersion = null;
        foreach (SqlMigration migration in migrations)
        {
            if (previousVersion.HasValue && previousVersion.Value == migration.Version)
            {
                throw new InvalidOperationException(
                    $"Duplicate migration version detected: {migration.Version}.");
            }

            previousVersion = migration.Version;
        }
    }

    private static IEnumerable<string> SplitSqlStatements(string script)
    {
        if (string.IsNullOrWhiteSpace(script))
        {
            yield break;
        }

        string normalized = script.Replace("\r\n", "\n", StringComparison.Ordinal);
        string[] statements = normalized.Split(';', StringSplitOptions.RemoveEmptyEntries);

        foreach (string statement in statements)
        {
            string trimmed = statement.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            yield return trimmed;
        }
    }

    private sealed record SqlMigration(long Version, string Name, string Script);

    private sealed class AppliedMigrationRow
    {
        public long Version { get; init; }
    }
}
