// -----------------------------------------------------------------------------
// File: Pages/PosPage.xaml.cs
// Purpose: Placeholder POS route navigation actions.
// Scope: Step 2 route validation only.
// -----------------------------------------------------------------------------

using POS.App.Navigation;
using POS.App.ViewModels;

namespace POS.App.Pages;

/// <summary>
/// Placeholder POS page for shell navigation checks.
/// </summary>
public partial class PosPage : ContentPage
{
    private readonly PosPageViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="PosPage"/> class.
    /// </summary>
    /// <param name="viewModel">Page view model.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModel"/> is <see langword="null"/>.</exception>
    public PosPage(PosPageViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        BindingContext = _viewModel;
    }

    /// <summary>
    /// Sets keyboard focus to primary navigation action.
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
            await DisplayAlert("POS Initialization Error", ex.Message, "OK");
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

    /// <summary>
    /// Adds item to cart from barcode/SKU input.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnAddItemClicked(object? sender, EventArgs e)
    {
        try
        {
            await _viewModel.AddFromScanOrSkuAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Add Item Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Adds item when user completes keyboard entry.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnScanOrSkuCompleted(object? sender, EventArgs e)
    {
        try
        {
            await _viewModel.AddFromScanOrSkuAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Add Item Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Removes a selected line from the cart.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnRemoveLineClicked(object? sender, EventArgs e)
    {
        try
        {
            if (sender is not Button button || button.CommandParameter is not string lineId)
            {
                return;
            }

            await _viewModel.RemoveLineAsync(lineId);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Remove Item Error", ex.Message, "OK");
        }
    }
}
