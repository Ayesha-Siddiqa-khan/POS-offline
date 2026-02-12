// -----------------------------------------------------------------------------
// File: Startup/AppAndMainPageSourceContractTests.cs
// Purpose: Guards startup source contracts in App.xaml.cs and MainPage.xaml.cs.
// Scope: Step 59 startup-shell and bootstrap UX source-contract coverage.
// -----------------------------------------------------------------------------

using Xunit;

namespace POS.App.Tests.Startup;

/// <summary>
/// Source-level contract tests for startup app and main-page code-behind logic.
/// </summary>
public sealed class AppAndMainPageSourceContractTests
{
    /// <summary>
    /// Verifies app constructor enforces non-null shell dependency.
    /// </summary>
    [Fact]
    public void AppSource_ShouldGuardNullAppShellInConstructor()
    {
        string source = LoadSource("src", "POS.App", "App.xaml.cs");

        Assert.Contains(
            "_appShell = appShell ?? throw new ArgumentNullException(nameof(appShell));",
            source,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies app window creation wraps failures with a stable diagnostic message.
    /// </summary>
    [Fact]
    public void AppSource_ShouldWrapCreateWindowFailuresWithDescriptiveMessage()
    {
        string source = LoadSource("src", "POS.App", "App.xaml.cs");

        Assert.Contains("return new Window(_appShell);", source, StringComparison.Ordinal);
        Assert.Contains(
            "throw new InvalidOperationException(\"Unable to create the initial POS shell window.\", ex);",
            source,
            StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies startup page appearance sets focus to the primary action and swallows focus failures.
    /// </summary>
    [Fact]
    public void MainPageSource_ShouldFocusPrimaryButtonOnAppearingAndSwallowFocusErrors()
    {
        string source = LoadSource("src", "POS.App", "MainPage.xaml.cs");

        Assert.Contains("protected override void OnAppearing()", source, StringComparison.Ordinal);
        Assert.Contains("base.OnAppearing();", source, StringComparison.Ordinal);
        Assert.Contains("RunStartupCheckButton.Focus();", source, StringComparison.Ordinal);

        // Keep this broad to allow comment/whitespace edits while locking the intent.
        Assert.Contains("Intentionally swallow focus exceptions", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies startup-check handler reports deterministic success/failure messages.
    /// </summary>
    [Fact]
    public void MainPageSource_ShouldReportStartupCheckSuccessAndFailureStatusText()
    {
        string source = LoadSource("src", "POS.App", "MainPage.xaml.cs");

        Assert.Contains("Startup check passed at", source, StringComparison.Ordinal);
        Assert.Contains("Startup check failed:", source, StringComparison.Ordinal);
        Assert.Contains("StatusLabel.Text", source, StringComparison.Ordinal);
    }

    private static string LoadSource(params string[] relativePathSegments)
    {
        string path = Path.Combine([GetRepositoryRoot(), .. relativePathSegments]);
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
