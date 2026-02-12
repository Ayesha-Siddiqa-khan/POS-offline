// -----------------------------------------------------------------------------
// File: Infrastructure/SqliteOptionsTests.cs
// Purpose: Validates SQLite option defaults and configuration guards.
// Scope: Step 46 configuration validation reliability coverage.
// -----------------------------------------------------------------------------

using POS.Infrastructure.Data;
using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="SqliteOptions"/>.
/// </summary>
public sealed class SqliteOptionsTests
{
    /// <summary>
    /// Verifies defaults are aligned with offline POS runtime expectations.
    /// </summary>
    [Fact]
    public void Constructor_ShouldExposeExpectedDefaults()
    {
        var options = new SqliteOptions();

        Assert.Equal(SqliteOptions.DefaultDatabaseFileName, options.DatabasePath);
        Assert.True(options.StoreDateTimeAsTicks);

        SQLiteOpenFlags expectedFlags =
            SQLiteOpenFlags.ReadWrite |
            SQLiteOpenFlags.Create |
            SQLiteOpenFlags.FullMutex |
            SQLiteOpenFlags.SharedCache;

        Assert.Equal(expectedFlags, options.OpenFlags);
    }

    /// <summary>
    /// Verifies missing database path values are rejected.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Validate_WithMissingDatabasePath_ShouldThrowInvalidOperationException(string? databasePath)
    {
        var options = new SqliteOptions
        {
            DatabasePath = databasePath!
        };

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(options.Validate);

        Assert.Equal("SQLite database path must be configured.", exception.Message);
    }

    /// <summary>
    /// Verifies invalid path formats surface a consistent invalid-operation wrapper.
    /// </summary>
    [Fact]
    public void Validate_WithInvalidPath_ShouldThrowInvalidOperationExceptionWithInnerException()
    {
        var options = new SqliteOptions
        {
            // A null character is invalid in .NET path APIs and should always fail validation.
            DatabasePath = $"invalid{'\0'}name.db3"
        };

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(options.Validate);

        Assert.Equal("SQLite database path is invalid.", exception.Message);
        Assert.NotNull(exception.InnerException);
        Assert.IsAssignableFrom<ArgumentException>(exception.InnerException);
    }

    /// <summary>
    /// Verifies relative paths are accepted for app-local database files.
    /// </summary>
    [Fact]
    public void Validate_WithRelativePath_ShouldNotThrow()
    {
        var options = new SqliteOptions
        {
            DatabasePath = Path.Combine("data", "pos.db3")
        };

        Exception? exception = Record.Exception(options.Validate);

        Assert.Null(exception);
    }

    /// <summary>
    /// Verifies absolute paths are accepted when they can be normalized.
    /// </summary>
    [Fact]
    public void Validate_WithAbsolutePath_ShouldNotThrow()
    {
        string tempDirectory = Path.Combine(Path.GetTempPath(), "pos-offline-tests");
        string databasePath = Path.Combine(tempDirectory, "options_validate.db3");

        var options = new SqliteOptions
        {
            DatabasePath = databasePath
        };

        Exception? exception = Record.Exception(options.Validate);

        Assert.Null(exception);
    }
}
