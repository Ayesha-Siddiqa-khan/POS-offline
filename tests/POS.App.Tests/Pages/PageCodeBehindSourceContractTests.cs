// -----------------------------------------------------------------------------
// File: Pages/PageCodeBehindSourceContractTests.cs
// Purpose: Guards source-level page code-behind contracts for navigation and UX flows.
// Scope: Step 60 page interaction source-contract coverage.
// -----------------------------------------------------------------------------

using Xunit;

namespace POS.App.Tests.Pages;

/// <summary>
/// Source-level contract tests for page code-behind files under <c>src/POS.App/Pages</c>.
/// </summary>
public sealed class PageCodeBehindSourceContractTests
{
    /// <summary>
    /// Verifies login page keeps constructor guard, initial focus intent, and route navigation wiring.
    /// </summary>
    [Fact]
    public void LoginPageSource_ShouldGuardDependencyFocusAndRouteNavigationContracts()
    {
        string source = LoadPageSource("LoginPage.xaml.cs");

        Assert.Contains(
            "_viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));",
            source,
            StringComparison.Ordinal);
        Assert.Contains("BindingContext = _viewModel;", source, StringComparison.Ordinal);
        Assert.Contains("UsernameEntry.Focus();", source, StringComparison.Ordinal);
        Assert.Contains("Focus failures should not block rendering.", source, StringComparison.Ordinal);

        Assert.Contains("await Shell.Current.GoToAsync(Routes.PosAbsolute);", source, StringComparison.Ordinal);
        Assert.Contains("await Shell.Current.GoToAsync(Routes.SettingsAbsolute);", source, StringComparison.Ordinal);
        Assert.Contains("await DisplayAlert(\"Sign-in Error\"", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies POS page maintains scanner lifecycle wiring, cart workflows, and expected route navigation calls.
    /// </summary>
    [Fact]
    public void PosPageSource_ShouldKeepScannerLifecycleAndNavigationContracts()
    {
        string source = LoadPageSource("PosPage.xaml.cs");

        Assert.Contains(
            "_viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));",
            source,
            StringComparison.Ordinal);
        Assert.Contains(
            "_barcodeScannerService = barcodeScannerService ?? throw new ArgumentNullException(nameof(barcodeScannerService));",
            source,
            StringComparison.Ordinal);
        Assert.Contains("BindingContext = _viewModel;", source, StringComparison.Ordinal);

        Assert.Contains("await _viewModel.InitializeAsync();", source, StringComparison.Ordinal);
        Assert.Contains("await StartScannerAsync();", source, StringComparison.Ordinal);
        Assert.Contains("await StopScannerAsync();", source, StringComparison.Ordinal);
        Assert.Contains("_barcodeScannerService.BarcodeScanned += OnBarcodeScanned;", source, StringComparison.Ordinal);
        Assert.Contains("_barcodeScannerService.BarcodeScanned -= OnBarcodeScanned;", source, StringComparison.Ordinal);

        Assert.Contains("await Shell.Current.GoToAsync(Routes.CheckoutAbsolute);", source, StringComparison.Ordinal);
        Assert.Contains("await Shell.Current.GoToAsync(Routes.InventoryAbsolute);", source, StringComparison.Ordinal);
        Assert.Contains("await Shell.Current.GoToAsync(Routes.ReportsAbsolute);", source, StringComparison.Ordinal);

        Assert.Contains("await _viewModel.AddFromScanOrSkuAsync();", source, StringComparison.Ordinal);
        Assert.Contains("BarcodeCameraScanStatus.Success", source, StringComparison.Ordinal);
        Assert.Contains("BarcodeCameraScanStatus.NotSupported", source, StringComparison.Ordinal);
        Assert.Contains("ScanOrSkuEntry.Focus();", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies checkout page keeps initialization, confirmation, payment reference, and navigation contracts.
    /// </summary>
    [Fact]
    public void CheckoutPageSource_ShouldKeepCheckoutConfirmationAndNavigationContracts()
    {
        string source = LoadPageSource("CheckoutPage.xaml.cs");

        Assert.Contains(
            "_viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));",
            source,
            StringComparison.Ordinal);
        Assert.Contains("await _viewModel.InitializeAsync();", source, StringComparison.Ordinal);
        Assert.Contains("BackToPosButton.Focus();", source, StringComparison.Ordinal);

        Assert.Contains("await Shell.Current.GoToAsync(Routes.PosAbsolute);", source, StringComparison.Ordinal);
        Assert.Contains("await Shell.Current.GoToAsync(Routes.SettingsAbsolute);", source, StringComparison.Ordinal);

        Assert.Contains("string? saleId = await _viewModel.CompleteCheckoutAsync();", source, StringComparison.Ordinal);
        Assert.Contains("await DisplayAlert(\"Sale Completed\"", source, StringComparison.Ordinal);
        Assert.Contains("if (!_viewModel.IsManualCardSelected)", source, StringComparison.Ordinal);
        Assert.Contains("Card Reference Required", source, StringComparison.Ordinal);
        Assert.Contains("Confirm Card Reference", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies inventory page keeps lookup, adjustment, and route navigation contracts.
    /// </summary>
    [Fact]
    public void InventoryPageSource_ShouldKeepLookupAdjustmentAndNavigationContracts()
    {
        string source = LoadPageSource("InventoryPage.xaml.cs");

        Assert.Contains(
            "_viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));",
            source,
            StringComparison.Ordinal);
        Assert.Contains("await _viewModel.InitializeAsync();", source, StringComparison.Ordinal);
        Assert.Contains("ScanOrSkuEntry.Focus();", source, StringComparison.Ordinal);

        Assert.Contains("await _viewModel.LookupProductAsync();", source, StringComparison.Ordinal);
        Assert.Contains("await _viewModel.ApplyAdjustmentAsync();", source, StringComparison.Ordinal);

        Assert.Contains("await Shell.Current.GoToAsync(Routes.PosAbsolute);", source, StringComparison.Ordinal);
        Assert.Contains("await Shell.Current.GoToAsync(Routes.ReportsAbsolute);", source, StringComparison.Ordinal);
        Assert.Contains("await DisplayAlert(\"Lookup Error\"", source, StringComparison.Ordinal);
        Assert.Contains("await DisplayAlert(\"Adjustment Error\"", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies reports page keeps refresh/export and manager sale action confirmation contracts.
    /// </summary>
    [Fact]
    public void ReportsPageSource_ShouldKeepReportAndSaleActionContracts()
    {
        string source = LoadPageSource("ReportsPage.xaml.cs");

        Assert.Contains(
            "_viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));",
            source,
            StringComparison.Ordinal);
        Assert.Contains("await _viewModel.InitializeAsync();", source, StringComparison.Ordinal);
        Assert.Contains("BackToPosButton.Focus();", source, StringComparison.Ordinal);

        Assert.Contains("await Shell.Current.GoToAsync(Routes.PosAbsolute);", source, StringComparison.Ordinal);
        Assert.Contains("await Shell.Current.GoToAsync(Routes.SettingsAbsolute);", source, StringComparison.Ordinal);

        Assert.Contains("await _viewModel.RefreshAsync();", source, StringComparison.Ordinal);
        Assert.Contains("string? exportedPath = await _viewModel.ExportCsvAsync();", source, StringComparison.Ordinal);
        Assert.Contains("await DisplayAlert(\"CSV Exported\"", source, StringComparison.Ordinal);

        Assert.Contains("bool success = await _viewModel.VoidSaleAsync();", source, StringComparison.Ordinal);
        Assert.Contains("bool success = await _viewModel.MarkSaleFullyRefundedAsync();", source, StringComparison.Ordinal);
        Assert.Contains("ConfirmSaleActionAsync", source, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies settings page keeps save/backup behavior and sign-out navigation contract.
    /// </summary>
    [Fact]
    public void SettingsPageSource_ShouldKeepSignOutSaveBackupAndNavigationContracts()
    {
        string source = LoadPageSource("SettingsPage.xaml.cs");

        Assert.Contains(
            "_viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));",
            source,
            StringComparison.Ordinal);
        Assert.Contains("await _viewModel.InitializeAsync();", source, StringComparison.Ordinal);
        Assert.Contains("BackToPosButton.Focus();", source, StringComparison.Ordinal);

        Assert.Contains("await _viewModel.SignOutAsync();", source, StringComparison.Ordinal);
        Assert.Contains("await Shell.Current.GoToAsync(Routes.LoginAbsolute);", source, StringComparison.Ordinal);
        Assert.Contains("await Shell.Current.GoToAsync(Routes.PosAbsolute);", source, StringComparison.Ordinal);

        Assert.Contains("await _viewModel.SaveAsync();", source, StringComparison.Ordinal);
        Assert.Contains("string? backupDirectory = await _viewModel.CreateBackupAsync();", source, StringComparison.Ordinal);
        Assert.Contains("await DisplayAlert(\"Backup Created\"", source, StringComparison.Ordinal);
    }

    private static string LoadPageSource(string fileName)
    {
        string path = Path.Combine(GetRepositoryRoot(), "src", "POS.App", "Pages", fileName);
        return File.ReadAllText(path);
    }

    private static string GetRepositoryRoot()
    {
        string path = AppContext.BaseDirectory;
        for (int i = 0; i < 10; i++)
        {
            if (File.Exists(Path.Combine(path, "POS.Offline.sln")))
            {
                return path;
            }

            path = Path.GetFullPath(Path.Combine(path, ".."));
        }

        throw new DirectoryNotFoundException("Could not locate repository root from test runtime base directory.");
    }
}
