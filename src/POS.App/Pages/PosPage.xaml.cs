// -----------------------------------------------------------------------------
// File: Pages/PosPage.xaml.cs
// Purpose: POS page interaction logic for cart actions and scanner input flow.
// Scope: Step 18 scanner lifecycle wiring and route navigation.
// -----------------------------------------------------------------------------

using POS.App.Navigation;
using POS.App.ViewModels;
using POS.Application.Abstractions;

namespace POS.App.Pages;

/// <summary>
/// Placeholder POS page for shell navigation checks.
/// </summary>
public partial class PosPage : ContentPage
{
    private readonly PosPageViewModel _viewModel;
    private readonly IBarcodeScannerService _barcodeScannerService;
    private readonly SemaphoreSlim _scanProcessingLock = new(1, 1);
    private bool _isScannerSubscribed;

    /// <summary>
    /// Initializes a new instance of the <see cref="PosPage"/> class.
    /// </summary>
    /// <param name="viewModel">Page view model.</param>
    /// <param name="barcodeScannerService">Scanner service.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModel"/> is <see langword="null"/>.</exception>
    public PosPage(PosPageViewModel viewModel, IBarcodeScannerService barcodeScannerService)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _barcodeScannerService = barcodeScannerService ?? throw new ArgumentNullException(nameof(barcodeScannerService));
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
            await StartScannerAsync();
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
    /// Stops scanner capture when page leaves foreground.
    /// </summary>
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();

        try
        {
            await StopScannerAsync();
        }
        catch
        {
            // Scanner shutdown failures should not block navigation.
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
    /// Initiates camera-based barcode scan workflow when available.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnCameraScanClicked(object? sender, EventArgs e)
    {
        try
        {
            BarcodeCameraScanResult scanResult = await _barcodeScannerService.ScanFromCameraAsync();
            switch (scanResult.Status)
            {
                case BarcodeCameraScanStatus.Success:
                {
                    string barcode = scanResult.Barcode!;
                    if (_barcodeScannerService.IsRunning)
                    {
                        await _barcodeScannerService.SubmitRawInputAsync(barcode);
                    }
                    else
                    {
                        _viewModel.ScanOrSkuInput = barcode;
                        await _viewModel.AddFromScanOrSkuAsync();
                    }

                    break;
                }

                case BarcodeCameraScanStatus.Cancelled:
                    // User cancellation is expected and should not raise an error.
                    break;

                case BarcodeCameraScanStatus.NotSupported:
                    await DisplayAlert("Camera Scan", scanResult.Message ?? "Camera scanning is not available.", "OK");
                    break;

                default:
                    await DisplayAlert("Camera Scan Error", scanResult.Message ?? "Unable to complete camera scan.", "OK");
                    break;
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Camera Scan Error", ex.Message, "OK");
        }
        finally
        {
            try
            {
                ScanOrSkuEntry.Focus();
            }
            catch
            {
                // Focus failures should not interrupt scan workflows.
            }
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
            string rawInput = ScanOrSkuEntry.Text ?? string.Empty;
            if (_barcodeScannerService.IsRunning)
            {
                await _barcodeScannerService.SubmitRawInputAsync(rawInput);
            }
            else
            {
                await _viewModel.AddFromScanOrSkuAsync();
            }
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

    /// <summary>
    /// Increases quantity for the selected cart line.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnIncreaseQuantityClicked(object? sender, EventArgs e)
    {
        try
        {
            if (sender is not Button button || button.CommandParameter is not string lineId)
            {
                return;
            }

            await _viewModel.IncreaseLineQuantityAsync(lineId);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Quantity Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Decreases quantity for the selected cart line.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnDecreaseQuantityClicked(object? sender, EventArgs e)
    {
        try
        {
            if (sender is not Button button || button.CommandParameter is not string lineId)
            {
                return;
            }

            await _viewModel.DecreaseLineQuantityAsync(lineId);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Quantity Error", ex.Message, "OK");
        }
    }

    private async Task StartScannerAsync()
    {
        if (!_isScannerSubscribed)
        {
            _barcodeScannerService.BarcodeScanned += OnBarcodeScanned;
            _isScannerSubscribed = true;
        }

        if (!_barcodeScannerService.IsRunning)
        {
            await _barcodeScannerService.StartAsync();
        }
    }

    private async Task StopScannerAsync()
    {
        if (_isScannerSubscribed)
        {
            _barcodeScannerService.BarcodeScanned -= OnBarcodeScanned;
            _isScannerSubscribed = false;
        }

        if (_barcodeScannerService.IsRunning)
        {
            await _barcodeScannerService.StopAsync();
        }
    }

    private async void OnBarcodeScanned(object? sender, BarcodeScannedEventArgs e)
    {
        try
        {
            await _scanProcessingLock.WaitAsync();

            // Keep Entry synchronized for accessibility/visual confirmation of scan input.
            _viewModel.ScanOrSkuInput = e.Barcode;
            await _viewModel.AddFromScanOrSkuAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Scan Error", ex.Message, "OK");
        }
        finally
        {
            _scanProcessingLock.Release();
        }
    }
}
