// -----------------------------------------------------------------------------
// File: Infrastructure/MigrationScriptConventionTests.cs
// Purpose: Guards migration script naming, ordering, and embedding conventions.
// Scope: Step 52 SQLite migration artifact contract coverage.
// -----------------------------------------------------------------------------

using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using POS.Infrastructure.Data;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests migration script artifacts used by <see cref="MigrationRunner"/>.
/// </summary>
public sealed class MigrationScriptConventionTests
{
    private const string MigrationResourcePrefix = "POS.Infrastructure.Data.Migrations.";
    private static readonly Regex MigrationFilePattern = new(
        @"^(?<version>\d{4})_[a-z0-9_]+\.sql$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Verifies migration file names follow versioned naming and contiguous sequencing.
    /// </summary>
    [Fact]
    public void MigrationFiles_ShouldFollowNamingConventionAndContiguousVersions()
    {
        string migrationsDirectory = GetMigrationsDirectory();
        string[] fileNames = Directory
            .GetFiles(migrationsDirectory, "*.sql", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(static name => !string.IsNullOrWhiteSpace(name))
            .Cast<string>()
            .OrderBy(static name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(fileNames);

        var parsed = new List<(long Version, string FileName)>();
        foreach (string fileName in fileNames)
        {
            Match match = MigrationFilePattern.Match(fileName);
            Assert.True(match.Success, $"Migration filename is invalid: {fileName}");

            long version = long.Parse(match.Groups["version"].Value, CultureInfo.InvariantCulture);
            parsed.Add((version, fileName));
        }

        long[] actualVersions = parsed
            .Select(static item => item.Version)
            .OrderBy(static version => version)
            .ToArray();

        long[] expectedVersions = Enumerable
            .Range(1, actualVersions.Length)
            .Select(static value => (long)value)
            .ToArray();

        Assert.Equal(expectedVersions, actualVersions);
    }

    /// <summary>
    /// Verifies every migration file is embedded as a resource consumed by the migration runner.
    /// </summary>
    [Fact]
    public void MigrationFiles_ShouldMatchEmbeddedResources()
    {
        string migrationsDirectory = GetMigrationsDirectory();
        string[] expectedResources = Directory
            .GetFiles(migrationsDirectory, "*.sql", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(static name => !string.IsNullOrWhiteSpace(name))
            .Select(static fileName => $"{MigrationResourcePrefix}{fileName}")
            .OrderBy(static name => name, StringComparer.Ordinal)
            .ToArray();

        string[] actualResources = typeof(MigrationRunner).Assembly
            .GetManifestResourceNames()
            .Where(static resourceName => resourceName.StartsWith(MigrationResourcePrefix, StringComparison.Ordinal))
            .OrderBy(static name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expectedResources, actualResources);
    }

    /// <summary>
    /// Verifies migration scripts are non-empty and include descriptive header metadata.
    /// </summary>
    [Fact]
    public void MigrationFiles_ShouldContainHeaderMetadataAndSqlStatements()
    {
        string migrationsDirectory = GetMigrationsDirectory();
        string[] migrationPaths = Directory.GetFiles(migrationsDirectory, "*.sql", SearchOption.TopDirectoryOnly);

        Assert.NotEmpty(migrationPaths);

        foreach (string migrationPath in migrationPaths)
        {
            string content = File.ReadAllText(migrationPath);
            string fileName = Path.GetFileName(migrationPath);

            Assert.False(string.IsNullOrWhiteSpace(content), $"Migration script is empty: {fileName}");
            Assert.Contains("Purpose:", content);
            Assert.Contains("-- File: Data/Migrations/", content);
            Assert.Matches(@"\b(CREATE|INSERT|UPDATE|DELETE|ALTER)\b", content);
        }
    }

    /// <summary>
    /// Verifies infrastructure project keeps wildcard embedding enabled for migration scripts.
    /// </summary>
    [Fact]
    public void InfrastructureProject_ShouldEmbedMigrationSqlWildcard()
    {
        string root = GetRepositoryRoot();
        string projectPath = Path.Combine(root, "src", "POS.Infrastructure", "POS.Infrastructure.csproj");

        string projectText = File.ReadAllText(projectPath);

        Assert.Contains("<EmbeddedResource Include=\"Data\\Migrations\\*.sql\" />", projectText);
    }

    private static string GetMigrationsDirectory()
    {
        string root = GetRepositoryRoot();
        string path = Path.Combine(root, "src", "POS.Infrastructure", "Data", "Migrations");

        Assert.True(Directory.Exists(path), $"Migrations directory was not found: {path}");
        return path;
    }

    private static string GetRepositoryRoot()
    {
        string path = AppContext.BaseDirectory;
        for (int i = 0; i < 8; i++)
        {
            if (File.Exists(Path.Combine(path, "POS.Offline.sln")))
            {
                return path;
            }

            path = Path.GetFullPath(Path.Combine(path, ".."));
        }

        throw new DirectoryNotFoundException("Could not locate repository root from test runtime base directory.");
    }
}
