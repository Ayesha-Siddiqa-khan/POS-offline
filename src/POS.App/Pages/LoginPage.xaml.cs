// -----------------------------------------------------------------------------
// File: Pages/LoginPage.xaml.cs
// Purpose: Placeholder login interaction logic for Step 2 route validation.
// Scope: Navigation-only behavior with no authentication logic yet.
// -----------------------------------------------------------------------------

using POS.App.Navigation;

namespace POS.App.Pages;

/// <summary>
/// Placeholder login page for Shell navigation testing.
/// </summary>
public partial class LoginPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LoginPage"/> class.
    /// </summary>
    public LoginPage()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Sets the initial keyboard focus when the page appears.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            UsernameEntry.Focus();
        }
        catch
        {
            // Focus failures should not block rendering.
        }
    }

    /// <summary>
    /// Navigates from login to POS placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The click event arguments.</param>
    private async void OnContinueClicked(object? sender, EventArgs e)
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
    /// Navigates from login to settings placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The click event arguments.</param>
    private async void OnGoToSettingsClicked(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(Routes.SettingsAbsolute);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", ex.Message, "OK");
        }
    }
}