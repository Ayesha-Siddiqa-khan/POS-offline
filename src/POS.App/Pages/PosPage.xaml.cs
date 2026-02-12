// -----------------------------------------------------------------------------
// File: Pages/PosPage.xaml.cs
// Purpose: Placeholder POS route navigation actions.
// Scope: Step 2 route validation only.
// -----------------------------------------------------------------------------

using POS.App.Navigation;

namespace POS.App.Pages;

/// <summary>
/// Placeholder POS page for shell navigation checks.
/// </summary>
public partial class PosPage : ContentPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PosPage"/> class.
    /// </summary>
    public PosPage()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Sets keyboard focus to primary navigation action.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            CheckoutButton.Focus();
        }
        catch
        {
            // Focus failures should not block page rendering.
        }
    }

    /// <summary>
    /// Navigates to checkout placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnGoToCheckoutClicked(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(Routes.CheckoutAbsolute);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Navigates to inventory placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnGoToInventoryClicked(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(Routes.InventoryAbsolute);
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