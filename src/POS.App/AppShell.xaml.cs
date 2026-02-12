// -----------------------------------------------------------------------------
// File: AppShell.xaml.cs
// Purpose: Defines the Shell root for route-based navigation.
// Scope: Step 2 only - placeholder route registration and startup behavior.
// -----------------------------------------------------------------------------

namespace POS.App;

/// <summary>
/// Shell host for application navigation.
/// </summary>
public partial class AppShell : Shell
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppShell"/> class.
    /// </summary>
    public AppShell()
    {
        InitializeComponent();
        // Route names are declared explicitly in AppShell.xaml via ShellContent Route values.
    }
}
