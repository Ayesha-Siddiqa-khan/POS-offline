// -----------------------------------------------------------------------------
// File: ViewModels/NavigationViewModels.cs
// Purpose: Lightweight placeholder view models for Step 2 page registration.
// Scope: Temporary route/navigation scaffolding before feature-specific state.
// -----------------------------------------------------------------------------

using CommunityToolkit.Mvvm.ComponentModel;
using POS.Application.Abstractions;
using POS.Domain.ValueObjects;
using System.Collections.ObjectModel;

namespace POS.App.ViewModels;

/// <summary>
/// Base observable view model for placeholder pages.
/// </summary>
public abstract partial class PageViewModelBase : ObservableObject
{
    /// <summary>
    /// Gets the display title for the page.
    /// </summary>
    public abstract string Title { get; }

    /// <summary>
    /// Gets the display description for the page.
    /// </summary>
    public abstract string Description { get; }
}

/// <summary>
/// Placeholder view model for the login page.
/// </summary>
public sealed partial class LoginPageViewModel : PageViewModelBase
{
    private readonly IAuthService _authService;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoginPageViewModel"/> class.
    /// </summary>
    /// <param name="authService">Authentication service.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="authService"/> is <see langword="null"/>.</exception>
    public LoginPageViewModel(IAuthService authService)
    {
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
    }

    /// <summary>
    /// Gets or sets entered username.
    /// </summary>
    private string _username = string.Empty;

    /// <summary>
    /// Gets or sets entered PIN/password.
    /// </summary>
    private string _pin = string.Empty;

    /// <summary>
    /// Gets current error message text.
    /// </summary>
    private string _errorMessage = string.Empty;

    /// <summary>
    /// Gets a value indicating whether error message should be shown.
    /// </summary>
    private bool _hasError;

    /// <summary>
    /// Gets a value indicating whether sign-in is currently running.
    /// </summary>
    private bool _isBusy;

    /// <summary>
    /// Gets or sets entered username.
    /// </summary>
    public string Username
    {
        get => _username;
        set => SetProperty(ref _username, value);
    }

    /// <summary>
    /// Gets or sets entered PIN/password.
    /// </summary>
    public string Pin
    {
        get => _pin;
        set => SetProperty(ref _pin, value);
    }

    /// <summary>
    /// Gets current error message text.
    /// </summary>
    public string ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    /// <summary>
    /// Gets a value indicating whether error message should be shown.
    /// </summary>
    public bool HasError
    {
        get => _hasError;
        private set => SetProperty(ref _hasError, value);
    }

    /// <summary>
    /// Gets a value indicating whether sign-in is currently running.
    /// </summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    /// <inheritdoc />
    public override string Title => "Login";

    /// <inheritdoc />
    public override string Description => "Authenticate and continue to POS.";

    /// <summary>
    /// Attempts sign-in using entered credentials.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns><see langword="true"/> when authentication succeeds.</returns>
    public async Task<bool> SignInAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        try
        {
            IsBusy = true;
            ClearError();

            AuthResult result = await _authService
                .SignInAsync(Username, Pin, cancellationToken)
                .ConfigureAwait(false);

            if (result.IsSuccess)
            {
                return true;
            }

            SetError(result.FailureReason ?? "Sign-in failed.");
            return false;
        }
        catch (Exception ex)
        {
            SetError(ex.Message);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void SetError(string message)
    {
        ErrorMessage = string.IsNullOrWhiteSpace(message) ? "An unknown error occurred." : message;
        HasError = true;
    }

    private void ClearError()
    {
        ErrorMessage = string.Empty;
        HasError = false;
    }
}

/// <summary>
/// Placeholder view model for the POS page.
/// </summary>
public sealed partial class PosPageViewModel : PageViewModelBase
{
    private readonly IProductService _productService;
    private readonly ICartService _cartService;
    private readonly ISettingsService _settingsService;
    private readonly Dictionary<string, string> _lineTitles = new(StringComparer.Ordinal);

    private string _scanOrSkuInput = string.Empty;
    private string _statusMessage = "Ready to scan barcode or enter SKU.";
    private bool _hasStatusError;
    private bool _isBusy;
    private string _subtotalText = "USD 0.00";
    private string _taxText = "USD 0.00";
    private string _totalText = "USD 0.00";
    private string _itemCountText = "0 items";

    /// <summary>
    /// Initializes a new instance of the <see cref="PosPageViewModel"/> class.
    /// </summary>
    /// <param name="productService">Product lookup service.</param>
    /// <param name="cartService">Cart state service.</param>
    /// <param name="settingsService">Settings service for default tax lookup.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when any required dependency is <see langword="null"/>.
    /// </exception>
    public PosPageViewModel(
        IProductService productService,
        ICartService cartService,
        ISettingsService settingsService)
    {
        _productService = productService ?? throw new ArgumentNullException(nameof(productService));
        _cartService = cartService ?? throw new ArgumentNullException(nameof(cartService));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
    }

    /// <summary>
    /// Gets collection of current cart lines for list rendering.
    /// </summary>
    public ObservableCollection<PosCartLineItemViewModel> CartLines { get; } = [];

    /// <summary>
    /// Gets or sets current scan/SKU input text.
    /// </summary>
    public string ScanOrSkuInput
    {
        get => _scanOrSkuInput;
        set => SetProperty(ref _scanOrSkuInput, value);
    }

    /// <summary>
    /// Gets current status message.
    /// </summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>
    /// Gets a value indicating whether status message is an error.
    /// </summary>
    public bool HasStatusError
    {
        get => _hasStatusError;
        private set => SetProperty(ref _hasStatusError, value);
    }

    /// <summary>
    /// Gets a value indicating whether add/remove operations are running.
    /// </summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    /// <summary>
    /// Gets subtotal display text.
    /// </summary>
    public string SubtotalText
    {
        get => _subtotalText;
        private set => SetProperty(ref _subtotalText, value);
    }

    /// <summary>
    /// Gets tax display text.
    /// </summary>
    public string TaxText
    {
        get => _taxText;
        private set => SetProperty(ref _taxText, value);
    }

    /// <summary>
    /// Gets total display text.
    /// </summary>
    public string TotalText
    {
        get => _totalText;
        private set => SetProperty(ref _totalText, value);
    }

    /// <summary>
    /// Gets item count display text.
    /// </summary>
    public string ItemCountText
    {
        get => _itemCountText;
        private set => SetProperty(ref _itemCountText, value);
    }

    /// <inheritdoc />
    public override string Title => "POS";

    /// <inheritdoc />
    public override string Description => "Main register workspace.";

    /// <summary>
    /// Loads current cart snapshot into bindable properties.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        CartSnapshot snapshot = await _cartService.GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        ApplySnapshot(snapshot);
    }

    /// <summary>
    /// Resolves scan/SKU input and adds matching product to cart.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns><see langword="true"/> when an item was added successfully.</returns>
    public async Task<bool> AddFromScanOrSkuAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        string input = ScanOrSkuInput.Trim();
        if (input.Length == 0)
        {
            SetStatusError("Enter a barcode or SKU.");
            return false;
        }

        try
        {
            IsBusy = true;

            ProductLookupResult? lookup = await _productService
                .FindByBarcodeAsync(input, cancellationToken)
                .ConfigureAwait(false);

            lookup ??= await _productService
                .FindBySkuAsync(input, cancellationToken)
                .ConfigureAwait(false);

            if (lookup is null)
            {
                SetStatusError("No product found for the entered barcode/SKU.");
                return false;
            }

            TaxRule defaultTaxRule = await GetDefaultTaxRuleAsync(cancellationToken).ConfigureAwait(false);
            string taxCode = string.IsNullOrWhiteSpace(lookup.Product.TaxCode) ? defaultTaxRule.TaxCode : lookup.Product.TaxCode!;

            HashSet<string> previousLineIds = (await _cartService.GetSnapshotAsync(cancellationToken).ConfigureAwait(false))
                .Lines
                .Select(static line => line.LineId)
                .ToHashSet(StringComparer.Ordinal);

            CartSnapshot updated = await _cartService.AddLineAsync(
                new CartLineInput(
                    lookup.Product.Id,
                    lookup.Variant?.Id,
                    1,
                    lookup.EffectiveUnitPrice,
                    taxCode,
                    defaultTaxRule.RateBasisPoints,
                    defaultTaxRule.IsInclusive),
                cancellationToken).ConfigureAwait(false);

            CartLineSnapshot? addedLine = updated.Lines.FirstOrDefault(line => !previousLineIds.Contains(line.LineId));
            if (addedLine is not null)
            {
                string displayTitle = lookup.Variant is null
                    ? lookup.Product.Name
                    : $"{lookup.Product.Name} ({lookup.Variant.Sku})";

                _lineTitles[addedLine.LineId] = displayTitle;
            }

            ApplySnapshot(updated);
            ScanOrSkuInput = string.Empty;
            SetStatusInfo($"Added: {lookup.Product.Name}");
            return true;
        }
        catch (Exception ex)
        {
            SetStatusError(ex.Message);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Removes a cart line by identifier.
    /// </summary>
    /// <param name="lineId">Line identifier.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A task representing the operation.</returns>
    public async Task RemoveLineAsync(string lineId, CancellationToken cancellationToken = default)
    {
        string normalizedLineId = EnsureRequired(lineId, nameof(lineId));

        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            CartSnapshot snapshot = await _cartService
                .RemoveLineAsync(normalizedLineId, cancellationToken)
                .ConfigureAwait(false);

            _lineTitles.Remove(normalizedLineId);
            ApplySnapshot(snapshot);
            SetStatusInfo("Line removed.");
        }
        catch (Exception ex)
        {
            SetStatusError(ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string EnsureRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        return value.Trim();
    }

    private async Task<TaxRule> GetDefaultTaxRuleAsync(CancellationToken cancellationToken)
    {
        TaxRule? configured = await _settingsService.GetDefaultTaxRuleAsync(cancellationToken).ConfigureAwait(false);
        return configured ?? new TaxRule("VAT", 0, false);
    }

    private void ApplySnapshot(CartSnapshot snapshot)
    {
        CartLines.Clear();

        foreach (CartLineSnapshot line in snapshot.Lines)
        {
            string title = _lineTitles.TryGetValue(line.LineId, out string? displayName)
                ? displayName
                : line.ProductId;

            string subtitle = string.IsNullOrWhiteSpace(line.ProductVariantId)
                ? $"Product: {line.ProductId}"
                : $"Product: {line.ProductId} | Variant: {line.ProductVariantId}";

            CartLines.Add(new PosCartLineItemViewModel(
                line.LineId,
                title,
                subtitle,
                $"Qty: {line.Quantity}",
                FormatMoney(line.LineTotal)));
        }

        SubtotalText = FormatMoney(snapshot.Subtotal);
        TaxText = FormatMoney(snapshot.TaxTotal);
        TotalText = FormatMoney(snapshot.GrandTotal);
        ItemCountText = snapshot.ItemCount == 1 ? "1 item" : $"{snapshot.ItemCount} items";
    }

    private static string FormatMoney(Money money)
    {
        decimal major = money.ToMajor();
        return $"{money.CurrencyCode} {major:0.00}";
    }

    private void SetStatusInfo(string message)
    {
        StatusMessage = message;
        HasStatusError = false;
    }

    private void SetStatusError(string message)
    {
        StatusMessage = string.IsNullOrWhiteSpace(message) ? "An unexpected error occurred." : message;
        HasStatusError = true;
    }
}

/// <summary>
/// Bindable line item representation for POS cart list.
/// </summary>
/// <param name="LineId">Line identifier.</param>
/// <param name="Title">Primary line title.</param>
/// <param name="Subtitle">Secondary line detail.</param>
/// <param name="QuantityText">Formatted quantity text.</param>
/// <param name="LineTotalText">Formatted total text.</param>
public sealed record PosCartLineItemViewModel(
    string LineId,
    string Title,
    string Subtitle,
    string QuantityText,
    string LineTotalText);

/// <summary>
/// Placeholder view model for the checkout page.
/// </summary>
public sealed partial class CheckoutPageViewModel : PageViewModelBase
{
    /// <inheritdoc />
    public override string Title => "Checkout";

    /// <inheritdoc />
    public override string Description => "Payment and confirmation placeholder.";
}

/// <summary>
/// Placeholder view model for the inventory page.
/// </summary>
public sealed partial class InventoryPageViewModel : PageViewModelBase
{
    /// <inheritdoc />
    public override string Title => "Inventory";

    /// <inheritdoc />
    public override string Description => "Stock movement placeholder.";
}

/// <summary>
/// Placeholder view model for the reports page.
/// </summary>
public sealed partial class ReportsPageViewModel : PageViewModelBase
{
    /// <inheritdoc />
    public override string Title => "Reports";

    /// <inheritdoc />
    public override string Description => "Sales and inventory reports placeholder.";
}

/// <summary>
/// Placeholder view model for the settings page.
/// </summary>
public sealed partial class SettingsPageViewModel : PageViewModelBase
{
    /// <inheritdoc />
    public override string Title => "Settings";

    /// <inheritdoc />
    public override string Description => "App and register configuration placeholder.";
}
