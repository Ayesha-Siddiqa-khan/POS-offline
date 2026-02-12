// -----------------------------------------------------------------------------
// File: MainPage.xaml.cs
// Purpose: Hosts temporary Step 1 verification interactions.
// Scope: Non-production scaffold page used to verify MAUI wiring.
// -----------------------------------------------------------------------------

namespace POS.App;

/// <summary>
/// Initial landing page for scaffolding verification.
/// </summary>
public partial class MainPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MainPage"/> class.
    /// </summary>
    public MainPage()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Sets initial keyboard focus to the primary action for better keyboard usability.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            // Layout order establishes logical focus order; this sets the starting focus point.
            RunStartupCheckButton.Focus();
        }
        catch
        {
            // Intentionally swallow focus exceptions to avoid blocking page rendering.
        }
    }

    /// <summary>
    /// Handles the startup-check action and reports a friendly status.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">Event arguments for the click action.</param>
    private void OnRunStartupCheckClicked(object? sender, EventArgs e)
    {
        try
        {
            StatusLabel.Text = $"Startup check passed at {DateTime.UtcNow:O}";
        }
        catch (Exception ex)
        {
            // Ensure failures are visible on-screen for quick manual diagnostics.
            StatusLabel.Text = $"Startup check failed: {ex.Message}";
        }
    }
}
