// -----------------------------------------------------------------------------
// File: App.xaml.cs
// Purpose: Defines the root MAUI application object and startup Shell host.
// Scope: Step 2 foundation that starts the app in route-enabled Shell.
// -----------------------------------------------------------------------------

namespace POS.App;

/// <summary>
/// Root MAUI application that initializes the Shell navigation host.
/// </summary>
public partial class App : Microsoft.Maui.Controls.Application
{
    private readonly AppShell _appShell;

    /// <summary>
    /// Initializes a new instance of the <see cref="App"/> class.
    /// </summary>
    /// <param name="appShell">The Shell instance resolved from dependency injection.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="appShell"/> is <see langword="null"/>.</exception>
    public App(AppShell appShell)
    {
        _appShell = appShell ?? throw new ArgumentNullException(nameof(appShell));

        InitializeComponent();
    }

    /// <summary>
    /// Creates the application window and assigns the shared Shell instance.
    /// </summary>
    /// <param name="activationState">Activation state supplied by the platform runtime.</param>
    /// <returns>The configured application <see cref="Window"/>.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the startup window cannot be created.</exception>
    protected override Window CreateWindow(IActivationState? activationState)
    {
        try
        {
            return new Window(_appShell);
        }
        catch (Exception ex)
        {
            // Re-throw a descriptive error so startup failures are diagnosable.
            throw new InvalidOperationException("Unable to create the initial POS shell window.", ex);
        }
    }
}
