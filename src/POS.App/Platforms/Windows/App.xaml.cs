// -----------------------------------------------------------------------------
// File: Platforms/Windows/App.xaml.cs
// Purpose: Provides the Windows-specific MAUI application entry point.
// Scope: Bootstrap only; business logic remains platform-independent.
// -----------------------------------------------------------------------------

namespace POS.App.WinUI;

/// <summary>
/// Windows application host for the MAUI app.
/// </summary>
public partial class App : MauiWinUIApplication
{
    /// <summary>
    /// Initializes the Windows app host.
    /// </summary>
    public App()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Creates the shared MAUI app container.
    /// </summary>
    /// <returns>The configured <see cref="MauiApp"/> instance.</returns>
    protected override MauiApp CreateMauiApp()
    {
        return MauiProgram.CreateMauiApp();
    }
}