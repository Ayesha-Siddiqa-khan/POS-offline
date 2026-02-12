// -----------------------------------------------------------------------------
// File: Pages/CheckoutPage.xaml.cs
// Purpose: Placeholder checkout navigation logic.
// Scope: Step 2 route skeleton only.
// -----------------------------------------------------------------------------

using POS.App.Navigation;

namespace POS.App.Pages;

/// <summary>
/// Placeholder checkout page used to validate shell routes.
/// </summary>
public partial class CheckoutPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CheckoutPage"/> class.
    /// </summary>
    public CheckoutPage()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Sets keyboard focus to the primary back action.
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
    /// Navigates back to the POS placeholder page.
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
    /// Navigates to settings placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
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