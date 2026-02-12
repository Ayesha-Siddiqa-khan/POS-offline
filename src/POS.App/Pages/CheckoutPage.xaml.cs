// -----------------------------------------------------------------------------
// File: Pages/CheckoutPage.xaml.cs
// Purpose: Placeholder checkout navigation logic.
// Scope: Step 2 route skeleton only.
// -----------------------------------------------------------------------------

using POS.App.Navigation;
using POS.App.ViewModels;

namespace POS.App.Pages;

/// <summary>
/// Placeholder checkout page used to validate shell routes.
/// </summary>
public partial class CheckoutPage : ContentPage
{
    private readonly CheckoutPageViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckoutPage"/> class.
    /// </summary>
    /// <param name="viewModel">Page view model.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModel"/> is <see langword="null"/>.</exception>
    public CheckoutPage(CheckoutPageViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        BindingContext = _viewModel;
    }

    /// <summary>
    /// Sets keyboard focus to the primary back action.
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
            await DisplayAlert("Checkout Error", ex.Message, "OK");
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

    /// <summary>
    /// Finalizes sale using selected payment method.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnCompleteSaleClicked(object? sender, EventArgs e)
    {
        try
        {
            bool proceed = await ConfirmCheckoutAsync();
            if (!proceed)
            {
                return;
            }

            string? saleId = await _viewModel.CompleteCheckoutAsync();
            if (string.IsNullOrWhiteSpace(saleId))
            {
                return;
            }

            await DisplayAlert("Sale Completed", $"Sale ID: {saleId}", "OK");
            await Shell.Current.GoToAsync(Routes.PosAbsolute);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Checkout Error", ex.Message, "OK");
        }
    }

    private async Task<bool> ConfirmCheckoutAsync()
    {
        bool confirmTotals = await DisplayAlert(
            "Confirm Sale",
            $"Payment: {_viewModel.PaymentMethod}\nTotal: {_viewModel.TotalText}\nProceed with checkout?",
            "Complete Sale",
            "Cancel");

        if (!confirmTotals)
        {
            return false;
        }

        if (!_viewModel.IsManualCardSelected)
        {
            return true;
        }

        string reference = _viewModel.PaymentReference.Trim();
        if (reference.Length == 0)
        {
            await DisplayAlert("Card Reference Required", "Enter a card reference before completing a manual card sale.", "OK");
            return false;
        }

        bool confirmReference = await DisplayAlert(
            "Confirm Card Reference",
            $"Use manual card reference '{reference}' for this sale?",
            "Use Reference",
            "Edit");

        return confirmReference;
    }
}
