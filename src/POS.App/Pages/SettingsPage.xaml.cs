// -----------------------------------------------------------------------------
// File: Pages/SettingsPage.xaml.cs
// Purpose: Placeholder settings navigation logic.
// Scope: Step 2 route skeleton only.
// -----------------------------------------------------------------------------

using POS.App.Navigation;

namespace POS.App.Pages;

/// <summary>
/// Placeholder settings page for shell route verification.
/// </summary>
public partial class SettingsPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsPage"/> class.
    /// </summary>
    public SettingsPage()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Sets keyboard focus to the primary navigation action.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            BackToPosButton.Focus();
        }
        catch
        {
            // Focus failures should not block page rendering.
        }
    }

    /// <summary>
    /// Navigates to the POS placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnBackToPosClicked(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(Routes.PosAbsolute);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Navigates back to the login placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnGoToLoginClicked(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(Routes.LoginAbsolute);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", ex.Message, "OK");
        }
    }
}