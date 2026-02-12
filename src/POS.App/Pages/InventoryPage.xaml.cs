// -----------------------------------------------------------------------------
// File: Pages/InventoryPage.xaml.cs
// Purpose: Placeholder inventory navigation logic.
// Scope: Step 2 route skeleton only.
// -----------------------------------------------------------------------------

using POS.App.Navigation;

namespace POS.App.Pages;

/// <summary>
/// Placeholder inventory page for shell route verification.
/// </summary>
public partial class InventoryPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InventoryPage"/> class.
    /// </summary>
    public InventoryPage()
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
    /// Navigates to reports placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnGoToReportsClicked(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(Routes.ReportsAbsolute);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", ex.Message, "OK");
        }
    }
}