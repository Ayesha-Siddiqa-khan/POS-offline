// -----------------------------------------------------------------------------
// File: Startup/WindowsPlatformAppSourceContractTests.cs
// Purpose: Guards source-level contracts for the Windows platform app host.
// Scope: Step 61 Windows bootstrap source-contract coverage.
// -----------------------------------------------------------------------------

using Xunit;

namespace POS.App.Tests.Startup;

/// <summary>
/// Source contract tests for <c>src/POS.App/Platforms/Windows/App.xaml.cs</c>.
/// </summary>
public sealed class WindowsPlatformAppSourceContractTests
{
    /// <summary>
    /// Verifies Windows host class remains in the expected namespace and inherits MAUI WinUI host type.
    /// </summary>
    [Fact]
    public void WindowsAppSource_ShouldDeclareExpectedNamespaceAndBaseType()
    {
        string source = LoadWindowsAppSource();

        Assert.Contains("namespace POS.App.WinUI;", source, StringComparison.Ordinal);
        Assert.Contains("public partial class App : MauiWinUIApplication", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies Windows app constructor initializes generated XAML components.
    /// </summary>
    [Fact]
    public void WindowsAppSource_ShouldCallInitializeComponentInConstructor()
    {
        string source = LoadWindowsAppSource();

        Assert.Contains("public App()", source, StringComparison.Ordinal);
        Assert.Contains("InitializeComponent();", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies Windows host uses shared MauiProgram factory for app container creation.
    /// </summary>
    [Fact]
    public void WindowsAppSource_ShouldCreateMauiAppThroughMauiProgramFactory()
    {
        string source = LoadWindowsAppSource();

        Assert.Contains("protected override MauiApp CreateMauiApp()", source, StringComparison.Ordinal);
        Assert.Contains("return MauiProgram.CreateMauiApp();", source, StringComparison.Ordinal);
    }

    private static string LoadWindowsAppSource()
    {
        string path = Path.Combine(GetRepositoryRoot(), "src", "POS.App", "Platforms", "Windows", "App.xaml.cs");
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
