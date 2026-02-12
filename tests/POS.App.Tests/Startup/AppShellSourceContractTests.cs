// -----------------------------------------------------------------------------
// File: Startup/AppShellSourceContractTests.cs
// Purpose: Guards source-level contracts for AppShell code-behind.
// Scope: Step 62 shell host source-contract coverage.
// -----------------------------------------------------------------------------

using Xunit;

namespace POS.App.Tests.Startup;

/// <summary>
/// Source contract tests for <c>src/POS.App/AppShell.xaml.cs</c>.
/// </summary>
public sealed class AppShellSourceContractTests
{
    /// <summary>
    /// Verifies AppShell remains a Shell host in the expected namespace.
    /// </summary>
    [Fact]
    public void AppShellSource_ShouldDeclareExpectedNamespaceAndBaseType()
    {
        string source = LoadAppShellSource();

        Assert.Contains("namespace POS.App;", source, StringComparison.Ordinal);
        Assert.Contains("public partial class AppShell : Shell", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies AppShell constructor initializes generated XAML components.
    /// </summary>
    [Fact]
    public void AppShellSource_ShouldCallInitializeComponentInConstructor()
    {
        string source = LoadAppShellSource();

        Assert.Contains("public AppShell()", source, StringComparison.Ordinal);
        Assert.Contains("InitializeComponent();", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies AppShell keeps route ownership in XAML instead of runtime code registration.
    /// </summary>
    [Fact]
    public void AppShellSource_ShouldNotRegisterRoutesInCodeBehind()
    {
        string source = LoadAppShellSource();

        Assert.DoesNotContain("Routing.RegisterRoute(", source, StringComparison.Ordinal);
    }

    private static string LoadAppShellSource()
    {
        string path = Path.Combine(GetRepositoryRoot(), "src", "POS.App", "AppShell.xaml.cs");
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
