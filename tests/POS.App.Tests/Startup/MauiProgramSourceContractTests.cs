// -----------------------------------------------------------------------------
// File: Startup/MauiProgramSourceContractTests.cs
// Purpose: Guards source-level DI registration and database path wiring in MauiProgram.
// Scope: Step 58 startup source-contract coverage.
// -----------------------------------------------------------------------------

using System.Text.RegularExpressions;
using Xunit;

namespace POS.App.Tests.Startup;

/// <summary>
/// Source contract tests for <c>src/POS.App/MauiProgram.cs</c>.
/// </summary>
public sealed class MauiProgramSourceContractTests
{
    /// <summary>
    /// Verifies required application/infrastructure registration hooks are present.
    /// </summary>
    [Fact]
    public void MauiProgram_ShouldRegisterApplicationAndInfrastructureLayers()
    {
        string source = LoadMauiProgramSource();

        Assert.Contains("services.AddPosApplication();", source, StringComparison.Ordinal);
        Assert.Contains("services.AddPosInfrastructure(options =>", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies all page types under <c>src/POS.App/Pages</c> are registered as transient services.
    /// </summary>
    [Fact]
    public void MauiProgram_ShouldRegisterAllPageTypesAsTransient()
    {
        string source = LoadMauiProgramSource();
        string pagesDirectory = Path.Combine(GetRepositoryRoot(), "src", "POS.App", "Pages");
        string[] pageTypeNames = Directory
            .GetFiles(pagesDirectory, "*Page.xaml.cs", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName)
            .Where(static fileName => !string.IsNullOrWhiteSpace(fileName))
            .Select(static fileName => fileName!.Replace(".xaml.cs", string.Empty, StringComparison.Ordinal))
            .OrderBy(static name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(pageTypeNames);

        foreach (string pageTypeName in pageTypeNames)
        {
            Assert.Contains($"services.AddTransient<{pageTypeName}>();", source, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Verifies all page view models declared in navigation view model source are registered as transient.
    /// </summary>
    [Fact]
    public void MauiProgram_ShouldRegisterAllPageViewModelsAsTransient()
    {
        string source = LoadMauiProgramSource();
        string navigationViewModelSource = File.ReadAllText(
            Path.Combine(GetRepositoryRoot(), "src", "POS.App", "ViewModels", "NavigationViewModels.cs"));

        string[] viewModelTypeNames = Regex
            .Matches(
                navigationViewModelSource,
                @"public\s+sealed\s+partial\s+class\s+(?<name>\w+PageViewModel)\b",
                RegexOptions.CultureInvariant)
            .Select(static match => match.Groups["name"].Value)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(static name => name, StringComparer.Ordinal)
            .ToArray();

        Assert.NotEmpty(viewModelTypeNames);

        foreach (string viewModelTypeName in viewModelTypeNames)
        {
            Assert.Contains($"services.AddTransient<{viewModelTypeName}>();", source, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// Verifies startup database path assignment uses app-data directory and default SQLite file name.
    /// </summary>
    [Fact]
    public void MauiProgram_ShouldUseAppDataDirectoryWithDefaultSqliteFileName()
    {
        string source = LoadMauiProgramSource();

        Assert.Matches(
            @"options\.DatabasePath\s*=\s*Path\.Combine\(\s*appDataDirectory\s*,\s*SqliteOptions\.DefaultDatabaseFileName\s*\)\s*;",
            source);
    }

    /// <summary>
    /// Verifies shared shell host is registered as singleton.
    /// </summary>
    [Fact]
    public void MauiProgram_ShouldRegisterAppShellAsSingleton()
    {
        string source = LoadMauiProgramSource();
        Assert.Contains("services.AddSingleton<AppShell>();", source, StringComparison.Ordinal);
    }

    private static string LoadMauiProgramSource()
    {
        string path = Path.Combine(GetRepositoryRoot(), "src", "POS.App", "MauiProgram.cs");
        return File.ReadAllText(path);
    }

    private static string GetRepositoryRoot()
    {
        string path = AppContext.BaseDirectory;
        for (int i = 0; i < 10; i++)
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
