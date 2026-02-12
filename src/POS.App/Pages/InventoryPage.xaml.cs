// -----------------------------------------------------------------------------
// File: Pages/InventoryPage.xaml.cs
// Purpose: Placeholder inventory navigation logic.
// Scope: Step 2 route skeleton only.
// -----------------------------------------------------------------------------

using POS.App.Navigation;
using POS.App.ViewModels;

namespace POS.App.Pages;

/// <summary>
/// Placeholder inventory page for shell route verification.
/// </summary>
public partial class InventoryPage : ContentPage
{
    private readonly InventoryPageViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="InventoryPage"/> class.
    /// </summary>
    /// <param name="viewModel">Page view model.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModel"/> is <see langword="null"/>.</exception>
    public InventoryPage(InventoryPageViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        BindingContext = _viewModel;
    }

    /// <summary>
    /// Sets keyboard focus to the primary navigation action.
    /// </summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            await _viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Inventory Error", ex.Message, "OK");
        }

        try
        {
            ScanOrSkuEntry.Focus();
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

    /// <summary>
    /// Performs product lookup for inventory details.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnLookupClicked(object? sender, EventArgs e)
    {
        try
        {
            await _viewModel.LookupProductAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lookup Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Performs inventory lookup on keyboard submit.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnLookupCompleted(object? sender, EventArgs e)
    {
        try
        {
            await _viewModel.LookupProductAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Lookup Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Applies a manager-approved inventory adjustment.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnApplyAdjustmentClicked(object? sender, EventArgs e)
    {
        try
        {
            await _viewModel.ApplyAdjustmentAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Adjustment Error", ex.Message, "OK");
        }
    }
}
