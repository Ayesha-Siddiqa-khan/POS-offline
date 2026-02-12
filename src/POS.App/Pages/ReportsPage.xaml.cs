// -----------------------------------------------------------------------------
// File: Pages/ReportsPage.xaml.cs
// Purpose: Placeholder reports navigation logic.
// Scope: Step 2 route skeleton only.
// -----------------------------------------------------------------------------

using POS.App.Navigation;
using POS.App.ViewModels;

namespace POS.App.Pages;

/// <summary>
/// Placeholder reports page for shell route verification.
/// </summary>
public partial class ReportsPage : ContentPage
{
    private readonly ReportsPageViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportsPage"/> class.
    /// </summary>
    /// <param name="viewModel">Page view model.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModel"/> is <see langword="null"/>.</exception>
    public ReportsPage(ReportsPageViewModel viewModel)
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
            await DisplayAlert("Reports Error", ex.Message, "OK");
        }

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

    /// <summary>
    /// Refreshes report summary data with current filters.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnRefreshClicked(object? sender, EventArgs e)
    {
        try
        {
            await _viewModel.RefreshAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Reports Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Exports current report summary as a CSV file in local app storage.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnExportCsvClicked(object? sender, EventArgs e)
    {
        try
        {
            string? exportedPath = await _viewModel.ExportCsvAsync();
            if (string.IsNullOrWhiteSpace(exportedPath))
            {
                return;
            }

            await DisplayAlert("CSV Exported", $"Saved to:\n{exportedPath}", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Export Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Voids the sale ID entered in manager sale-actions input.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnVoidSaleClicked(object? sender, EventArgs e)
    {
        try
        {
            string saleId = _viewModel.SaleActionSaleIdInput.Trim();
            if (saleId.Length == 0)
            {
                await DisplayAlert("Sale ID Required", "Enter a sale ID before attempting void or refund.", "OK");
                return;
            }

            bool confirm = await ConfirmSaleActionAsync(
                title: "Confirm Void",
                message: $"Void sale '{saleId}'? This action cannot be undone.",
                accept: "Void Sale");

            if (!confirm)
            {
                return;
            }

            bool success = await _viewModel.VoidSaleAsync();
            if (success)
            {
                await DisplayAlert("Sale Updated", "Sale was voided successfully.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Void Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Marks the sale ID entered in manager sale-actions input as fully refunded.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnRefundSaleClicked(object? sender, EventArgs e)
    {
        try
        {
            string saleId = _viewModel.SaleActionSaleIdInput.Trim();
            if (saleId.Length == 0)
            {
                await DisplayAlert("Sale ID Required", "Enter a sale ID before attempting void or refund.", "OK");
                return;
            }

            bool confirm = await ConfirmSaleActionAsync(
                title: "Confirm Refund",
                message: $"Mark sale '{saleId}' as fully refunded? Inventory will be restored.",
                accept: "Apply Refund");

            if (!confirm)
            {
                return;
            }

            bool success = await _viewModel.MarkSaleFullyRefundedAsync();
            if (success)
            {
                await DisplayAlert("Sale Updated", "Sale was marked fully refunded.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Refund Error", ex.Message, "OK");
        }
    }

    private Task<bool> ConfirmSaleActionAsync(string title, string message, string accept)
    {
        return DisplayAlert(title, message, accept, "Cancel");
    }
}
