// -----------------------------------------------------------------------------
// File: ViewModels/NavigationViewModels.cs
// Purpose: Lightweight placeholder view models for Step 2 page registration.
// Scope: Temporary route/navigation scaffolding before feature-specific state.
// -----------------------------------------------------------------------------

using CommunityToolkit.Mvvm.ComponentModel;
using POS.Application.Abstractions;
using POS.Application.DTOs;
using POS.Domain.Entities;
using POS.Domain.ValueObjects;
using System.Collections.ObjectModel;
using System.Text;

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

    /// <summary>
    /// Increases quantity for the given cart line by one.
    /// </summary>
    /// <param name="lineId">Line identifier.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public Task IncreaseLineQuantityAsync(string lineId, CancellationToken cancellationToken = default)
    {
        return AdjustLineQuantityAsync(lineId, +1, cancellationToken);
    }

    /// <summary>
    /// Decreases quantity for the given cart line by one.
    /// </summary>
    /// <param name="lineId">Line identifier.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public Task DecreaseLineQuantityAsync(string lineId, CancellationToken cancellationToken = default)
    {
        return AdjustLineQuantityAsync(lineId, -1, cancellationToken);
    }

    private async Task AdjustLineQuantityAsync(string lineId, int delta, CancellationToken cancellationToken)
    {
        string normalizedLineId = EnsureRequired(lineId, nameof(lineId));
        if (delta is 0)
        {
            return;
        }

        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;

            CartSnapshot currentSnapshot = await _cartService.GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
            CartLineSnapshot? line = currentSnapshot.Lines.FirstOrDefault(item => item.LineId == normalizedLineId);
            if (line is null)
            {
                SetStatusError("Cart line was not found.");
                return;
            }

            int nextQuantity = checked(line.Quantity + delta);
            CartSnapshot updatedSnapshot;

            if (nextQuantity <= 0)
            {
                updatedSnapshot = await _cartService.RemoveLineAsync(normalizedLineId, cancellationToken).ConfigureAwait(false);
                _lineTitles.Remove(normalizedLineId);
                ApplySnapshot(updatedSnapshot);
                SetStatusInfo("Line removed.");
                return;
            }

            updatedSnapshot = await _cartService
                .UpdateLineQuantityAsync(normalizedLineId, nextQuantity, cancellationToken)
                .ConfigureAwait(false);

            ApplySnapshot(updatedSnapshot);
            SetStatusInfo($"Quantity updated: {nextQuantity}");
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
    private const int MaxCustomerIdLength = 64;
    private const int MaxCustomerDisplayNameLength = 120;
    private const string DefaultReceiptHeader = "OFFLINE POS RECEIPT";
    private const string DefaultReceiptFooter = "Thank you.";

    private readonly ICartService _cartService;
    private readonly ISalesService _salesService;
    private readonly IAuthService _authService;
    private readonly ISettingsService _settingsService;
    private readonly IReceiptPrinter _receiptPrinter;

    private string _paymentMethod = "Cash";
    private string _paymentReference = string.Empty;
    private string _customerIdInput = string.Empty;
    private string _customerDisplayNameInput = string.Empty;
    private bool _isManualCardSelected;
    private bool _isBusy;
    private string _statusMessage = "Ready to checkout.";
    private bool _hasStatusError;
    private string _subtotalText = "USD 0.00";
    private string _taxText = "USD 0.00";
    private string _totalText = "USD 0.00";
    private string _itemCountText = "0 items";

    /// <summary>
    /// Initializes a new instance of the <see cref="CheckoutPageViewModel"/> class.
    /// </summary>
    /// <param name="cartService">Cart service.</param>
    /// <param name="salesService">Sales service.</param>
    /// <param name="authService">Authentication service.</param>
    /// <param name="settingsService">Settings service.</param>
    /// <param name="receiptPrinter">Receipt printer abstraction.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when any required dependency is <see langword="null"/>.
    /// </exception>
    public CheckoutPageViewModel(
        ICartService cartService,
        ISalesService salesService,
        IAuthService authService,
        ISettingsService settingsService,
        IReceiptPrinter receiptPrinter)
    {
        _cartService = cartService ?? throw new ArgumentNullException(nameof(cartService));
        _salesService = salesService ?? throw new ArgumentNullException(nameof(salesService));
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _receiptPrinter = receiptPrinter ?? throw new ArgumentNullException(nameof(receiptPrinter));
    }

    /// <summary>
    /// Gets checkout line items for rendering.
    /// </summary>
    public ObservableCollection<CheckoutLineItemViewModel> CheckoutLines { get; } = [];

    /// <summary>
    /// Gets available payment method options.
    /// </summary>
    public IReadOnlyList<string> PaymentMethods { get; } = ["Cash", "Manual Card"];

    /// <summary>
    /// Gets or sets selected payment method label.
    /// </summary>
    public string PaymentMethod
    {
        get => _paymentMethod;
        set
        {
            if (SetProperty(ref _paymentMethod, value))
            {
                IsManualCardSelected = string.Equals(value, "Manual Card", StringComparison.Ordinal);
            }
        }
    }

    /// <summary>
    /// Gets or sets optional payment reference.
    /// </summary>
    public string PaymentReference
    {
        get => _paymentReference;
        set => SetProperty(ref _paymentReference, value);
    }

    /// <summary>
    /// Gets or sets optional customer ID input used to associate sale to a customer profile.
    /// </summary>
    public string CustomerIdInput
    {
        get => _customerIdInput;
        set => SetProperty(ref _customerIdInput, value);
    }

    /// <summary>
    /// Gets or sets optional customer display name input.
    /// </summary>
    public string CustomerDisplayNameInput
    {
        get => _customerDisplayNameInput;
        set => SetProperty(ref _customerDisplayNameInput, value);
    }

    /// <summary>
    /// Gets a value indicating whether manual card fields should be shown.
    /// </summary>
    public bool IsManualCardSelected
    {
        get => _isManualCardSelected;
        private set => SetProperty(ref _isManualCardSelected, value);
    }

    /// <summary>
    /// Gets a value indicating whether checkout operation is running.
    /// </summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    /// <summary>
    /// Gets status message text.
    /// </summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>
    /// Gets a value indicating whether current status is an error.
    /// </summary>
    public bool HasStatusError
    {
        get => _hasStatusError;
        private set => SetProperty(ref _hasStatusError, value);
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
    public override string Title => "Checkout";

    /// <inheritdoc />
    public override string Description => "Payment and confirmation.";

    /// <summary>
    /// Loads checkout line/totals snapshot.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        CartSnapshot snapshot = await _cartService.GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        ApplySnapshot(snapshot);
    }

    /// <summary>
    /// Finalizes checkout and persists sale.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The completed sale ID on success; otherwise <see langword="null"/>.</returns>
    public async Task<string?> CompleteCheckoutAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return null;
        }

        try
        {
            IsBusy = true;

            CartSnapshot snapshot = await _cartService.GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
            if (snapshot.Lines.Count == 0)
            {
                SetStatusError("Cart is empty.");
                return null;
            }

            AuthSession? session = await _authService.GetCurrentSessionAsync(cancellationToken).ConfigureAwait(false);
            if (session is null)
            {
                SetStatusError("No active session. Please sign in again.");
                return null;
            }

            POS.Domain.Enums.PaymentMethod paymentMethod = string.Equals(PaymentMethod, "Manual Card", StringComparison.Ordinal)
                ? POS.Domain.Enums.PaymentMethod.ManualCard
                : POS.Domain.Enums.PaymentMethod.Cash;

            string? reference = string.IsNullOrWhiteSpace(PaymentReference) ? null : PaymentReference.Trim();
            if (paymentMethod == POS.Domain.Enums.PaymentMethod.ManualCard && reference is null)
            {
                SetStatusError("Manual card reference is required.");
                return null;
            }

            TaxRule defaultTaxRule = await GetDefaultTaxRuleAsync(cancellationToken).ConfigureAwait(false);
            IReadOnlyCollection<CheckoutLineRequest> lines = snapshot.Lines
                .Select(line => new CheckoutLineRequest(
                    line.ProductId,
                    line.ProductVariantId,
                    line.Quantity,
                    line.UnitPrice.MinorAmount,
                    defaultTaxRule.TaxCode,
                    defaultTaxRule.RateBasisPoints,
                    defaultTaxRule.IsInclusive))
                .ToArray();

            IReadOnlyCollection<CheckoutPaymentRequest> payments =
            [
                new CheckoutPaymentRequest(
                    paymentMethod,
                    snapshot.GrandTotal.MinorAmount,
                    reference)
            ];

            (string branchId, string registerId) = await GetRegisterAssignmentAsync(cancellationToken).ConfigureAwait(false);
            string? customerId = NormalizeOptionalValue(CustomerIdInput);
            string? customerDisplayName = NormalizeOptionalValue(CustomerDisplayNameInput);

            if (customerId is not null && customerId.Length > MaxCustomerIdLength)
            {
                SetStatusError($"Customer ID must be {MaxCustomerIdLength} characters or fewer.");
                return null;
            }

            if (customerDisplayName is not null && customerDisplayName.Length > MaxCustomerDisplayNameLength)
            {
                SetStatusError($"Customer name must be {MaxCustomerDisplayNameLength} characters or fewer.");
                return null;
            }

            if (customerDisplayName is not null && customerId is null)
            {
                customerId = BuildGeneratedCustomerId();
            }

            CheckoutRequest request = new(
                branchId,
                registerId,
                session.UserId,
                snapshot.GrandTotal.CurrencyCode,
                lines,
                payments,
                customerId: customerId,
                customerDisplayName: customerDisplayName,
                requestedAtUtc: DateTime.UtcNow);

            CheckoutResult result = await _salesService.FinalizeAsync(request, cancellationToken).ConfigureAwait(false);
            string printStatusSuffix = await TryPrintReceiptAsync(
                result,
                snapshot,
                session,
                paymentMethod,
                customerId,
                customerDisplayName,
                reference,
                cancellationToken).ConfigureAwait(false);

            await _cartService.ClearAsync(cancellationToken).ConfigureAwait(false);
            ApplySnapshot(await _cartService.GetSnapshotAsync(cancellationToken).ConfigureAwait(false));

            SetStatusInfo($"Sale completed: {result.SaleId}{printStatusSuffix}");
            PaymentReference = string.Empty;
            CustomerIdInput = string.Empty;
            CustomerDisplayNameInput = string.Empty;
            return result.SaleId;
        }
        catch (Exception ex)
        {
            SetStatusError(ex.Message);
            return null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<TaxRule> GetDefaultTaxRuleAsync(CancellationToken cancellationToken)
    {
        TaxRule? configured = await _settingsService.GetDefaultTaxRuleAsync(cancellationToken).ConfigureAwait(false);
        return configured ?? new TaxRule("VAT", 0, false);
    }

    private async Task<(string BranchId, string RegisterId)> GetRegisterAssignmentAsync(CancellationToken cancellationToken)
    {
        string branchId = await _settingsService.GetAssignedBranchIdAsync(cancellationToken).ConfigureAwait(false);
        string registerId = await _settingsService.GetAssignedRegisterIdAsync(cancellationToken).ConfigureAwait(false);
        return (branchId, registerId);
    }

    private void ApplySnapshot(CartSnapshot snapshot)
    {
        CheckoutLines.Clear();
        foreach (CartLineSnapshot line in snapshot.Lines)
        {
            string title = string.IsNullOrWhiteSpace(line.ProductVariantId)
                ? line.ProductId
                : $"{line.ProductId} ({line.ProductVariantId})";

            CheckoutLines.Add(new CheckoutLineItemViewModel(
                title,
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

    private static string? NormalizeOptionalValue(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string BuildGeneratedCustomerId()
    {
        return $"customer-{Guid.NewGuid():N}";
    }

    private async Task<string> TryPrintReceiptAsync(
        CheckoutResult checkoutResult,
        CartSnapshot cartSnapshot,
        AuthSession session,
        POS.Domain.Enums.PaymentMethod paymentMethod,
        string? customerId,
        string? customerDisplayName,
        string? paymentReference,
        CancellationToken cancellationToken)
    {
        try
        {
            bool printerAvailable = await _receiptPrinter.IsAvailableAsync(cancellationToken).ConfigureAwait(false);
            if (!printerAvailable)
            {
                return " (receipt printer unavailable)";
            }

            string printableContent = BuildPrintableReceipt(
                checkoutResult,
                cartSnapshot,
                session,
                paymentMethod,
                customerId,
                customerDisplayName,
                paymentReference,
                await _settingsService.GetReceiptHeaderAsync(cancellationToken).ConfigureAwait(false),
                await _settingsService.GetReceiptFooterAsync(cancellationToken).ConfigureAwait(false));

            ReceiptPrintResult printResult = await _receiptPrinter
                .PrintAsync(checkoutResult.SaleId, printableContent, cancellationToken)
                .ConfigureAwait(false);

            if (!printResult.IsSuccess)
            {
                string failureReason = string.IsNullOrWhiteSpace(printResult.FailureReason)
                    ? "unknown reason"
                    : printResult.FailureReason!;

                return $" (receipt not printed: {failureReason})";
            }

            return string.IsNullOrWhiteSpace(printResult.JobId)
                ? " (receipt printed)"
                : $" (receipt print job: {printResult.JobId})";
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return $" (receipt not printed: {ex.Message})";
        }
    }

    private static string BuildPrintableReceipt(
        CheckoutResult checkoutResult,
        CartSnapshot cartSnapshot,
        AuthSession session,
        POS.Domain.Enums.PaymentMethod paymentMethod,
        string? customerId,
        string? customerDisplayName,
        string? paymentReference,
        string? receiptHeader,
        string? receiptFooter)
    {
        StringBuilder builder = new();
        builder.AppendLine(string.IsNullOrWhiteSpace(receiptHeader) ? DefaultReceiptHeader : receiptHeader.Trim());
        builder.AppendLine($"Sale ID: {checkoutResult.SaleId}");
        builder.AppendLine($"Date (UTC): {checkoutResult.CompletedAtUtc:yyyy-MM-dd HH:mm:ss}");
        builder.AppendLine($"Cashier: {session.Username}");

        if (!string.IsNullOrWhiteSpace(customerDisplayName) || !string.IsNullOrWhiteSpace(customerId))
        {
            string primary = !string.IsNullOrWhiteSpace(customerDisplayName)
                ? customerDisplayName.Trim()
                : customerId!.Trim();

            builder.AppendLine($"Customer: {primary}");

            if (!string.IsNullOrWhiteSpace(customerDisplayName) &&
                !string.IsNullOrWhiteSpace(customerId) &&
                !string.Equals(customerDisplayName.Trim(), customerId.Trim(), StringComparison.Ordinal))
            {
                builder.AppendLine($"Customer ID: {customerId.Trim()}");
            }
        }

        builder.AppendLine($"Payment: {FormatPaymentMethod(paymentMethod)}");

        if (!string.IsNullOrWhiteSpace(paymentReference))
        {
            builder.AppendLine($"Reference: {paymentReference.Trim()}");
        }

        builder.AppendLine("--------------------------------");

        foreach (CartLineSnapshot line in cartSnapshot.Lines)
        {
            string lineIdentity = string.IsNullOrWhiteSpace(line.ProductVariantId)
                ? line.ProductId
                : $"{line.ProductId}/{line.ProductVariantId}";

            builder.AppendLine($"{lineIdentity} x{line.Quantity} {FormatMoney(line.LineTotal)}");
        }

        builder.AppendLine("--------------------------------");
        builder.AppendLine($"Subtotal: {FormatMoney(checkoutResult.CurrencyCode, checkoutResult.SubtotalMinor)}");
        builder.AppendLine($"Tax: {FormatMoney(checkoutResult.CurrencyCode, checkoutResult.TaxMinor)}");
        builder.AppendLine($"Total: {FormatMoney(checkoutResult.CurrencyCode, checkoutResult.TotalMinor)}");
        builder.AppendLine($"Paid: {FormatMoney(checkoutResult.CurrencyCode, checkoutResult.PaidMinor)}");

        if (checkoutResult.ChangeDueMinor > 0)
        {
            builder.AppendLine($"Change: {FormatMoney(checkoutResult.CurrencyCode, checkoutResult.ChangeDueMinor)}");
        }

        builder.AppendLine(string.IsNullOrWhiteSpace(receiptFooter) ? DefaultReceiptFooter : receiptFooter.Trim());
        return builder.ToString();
    }

    private static string FormatMoney(string currencyCode, long minorAmount)
    {
        decimal majorAmount = minorAmount / 100m;
        return $"{currencyCode} {majorAmount:0.00}";
    }

    private static string FormatPaymentMethod(POS.Domain.Enums.PaymentMethod paymentMethod)
    {
        return paymentMethod switch
        {
            POS.Domain.Enums.PaymentMethod.Cash => "Cash",
            POS.Domain.Enums.PaymentMethod.ManualCard => "Manual Card",
            _ => paymentMethod.ToString()
        };
    }

    private void SetStatusInfo(string message)
    {
        StatusMessage = message;
        HasStatusError = false;
    }

    private void SetStatusError(string message)
    {
        StatusMessage = string.IsNullOrWhiteSpace(message) ? "Checkout failed." : message;
        HasStatusError = true;
    }
}

/// <summary>
/// Bindable checkout line item representation.
/// </summary>
/// <param name="Title">Primary line title.</param>
/// <param name="QuantityText">Formatted quantity text.</param>
/// <param name="LineTotalText">Formatted line total text.</param>
public sealed record CheckoutLineItemViewModel(
    string Title,
    string QuantityText,
    string LineTotalText);

/// <summary>
/// Placeholder view model for the inventory page.
/// </summary>
public sealed partial class InventoryPageViewModel : PageViewModelBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IProductService _productService;
    private readonly ISettingsService _settingsService;
    private readonly IAuthService _authService;
    private readonly IAuditService _auditService;

    private string _scanOrSkuInput = string.Empty;
    private string _selectedProductName = "No product selected.";
    private string? _selectedProductId;
    private string? _selectedVariantId;
    private string _onHandText = "On Hand: 0";

    private string _adjustmentQuantityInput = string.Empty;
    private string _adjustmentReasonInput = string.Empty;
    private bool _isBusy;
    private string _statusMessage = "Ready.";
    private bool _hasStatusError;

    /// <summary>
    /// Initializes a new instance of the <see cref="InventoryPageViewModel"/> class.
    /// </summary>
    /// <param name="inventoryService">Inventory service.</param>
    /// <param name="productService">Product lookup service.</param>
    /// <param name="settingsService">Settings service for branch assignment lookup.</param>
    /// <param name="authService">Authentication service.</param>
    /// <param name="auditService">Audit service for privileged operation logs.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when any required dependency is <see langword="null"/>.
    /// </exception>
    public InventoryPageViewModel(
        IInventoryService inventoryService,
        IProductService productService,
        ISettingsService settingsService,
        IAuthService authService,
        IAuditService auditService)
    {
        _inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
        _productService = productService ?? throw new ArgumentNullException(nameof(productService));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _auditService = auditService ?? throw new ArgumentNullException(nameof(auditService));
    }

    /// <summary>
    /// Gets movement list rows for recent-history display.
    /// </summary>
    public ObservableCollection<InventoryMovementItemViewModel> RecentMovements { get; } = [];

    /// <summary>
    /// Gets or sets scan/SKU input.
    /// </summary>
    public string ScanOrSkuInput
    {
        get => _scanOrSkuInput;
        set => SetProperty(ref _scanOrSkuInput, value);
    }

    /// <summary>
    /// Gets selected product display name.
    /// </summary>
    public string SelectedProductName
    {
        get => _selectedProductName;
        private set => SetProperty(ref _selectedProductName, value);
    }

    /// <summary>
    /// Gets on-hand display text.
    /// </summary>
    public string OnHandText
    {
        get => _onHandText;
        private set => SetProperty(ref _onHandText, value);
    }

    /// <summary>
    /// Gets or sets adjustment quantity input.
    /// </summary>
    public string AdjustmentQuantityInput
    {
        get => _adjustmentQuantityInput;
        set => SetProperty(ref _adjustmentQuantityInput, value);
    }

    /// <summary>
    /// Gets or sets adjustment reason input.
    /// </summary>
    public string AdjustmentReasonInput
    {
        get => _adjustmentReasonInput;
        set => SetProperty(ref _adjustmentReasonInput, value);
    }

    /// <summary>
    /// Gets a value indicating whether inventory operation is running.
    /// </summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    /// <summary>
    /// Gets status message text.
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

    /// <inheritdoc />
    public override string Title => "Inventory";

    /// <inheritdoc />
    public override string Description => "Stock lookup and adjustments.";

    /// <summary>
    /// Initializes the inventory screen state.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        // Initial load is intentionally lightweight until a product is selected.
        SetStatusInfo("Scan barcode or enter SKU to inspect stock.");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Resolves product by barcode/SKU and loads on-hand/movement information.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public async Task LookupProductAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        string input = ScanOrSkuInput.Trim();
        if (input.Length == 0)
        {
            SetStatusError("Enter a barcode or SKU.");
            return;
        }

        try
        {
            IsBusy = true;

            ProductLookupResult? lookup = await _productService.FindByBarcodeAsync(input, cancellationToken).ConfigureAwait(false);
            lookup ??= await _productService.FindBySkuAsync(input, cancellationToken).ConfigureAwait(false);

            if (lookup is null)
            {
                SetStatusError("No product found.");
                return;
            }

            _selectedProductId = lookup.Product.Id;
            _selectedVariantId = lookup.Variant?.Id;
            SelectedProductName = lookup.Variant is null
                ? lookup.Product.Name
                : $"{lookup.Product.Name} ({lookup.Variant.Sku})";

            await RefreshInventoryForSelectedProductAsync(cancellationToken).ConfigureAwait(false);
            SetStatusInfo("Product loaded.");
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

    /// <summary>
    /// Applies a manual inventory adjustment for selected product.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public async Task ApplyAdjustmentAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_selectedProductId))
        {
            SetStatusError("Select a product first.");
            return;
        }

        if (!int.TryParse(AdjustmentQuantityInput, out int quantityDelta) || quantityDelta == 0)
        {
            SetStatusError("Adjustment quantity must be a non-zero integer.");
            return;
        }

        string reason = AdjustmentReasonInput.Trim();
        if (reason.Length == 0)
        {
            SetStatusError("Adjustment reason is required.");
            return;
        }

        try
        {
            IsBusy = true;
            string branchId = await _settingsService.GetAssignedBranchIdAsync(cancellationToken).ConfigureAwait(false);

            AuthSession? session = await _authService.GetCurrentSessionAsync(cancellationToken).ConfigureAwait(false);
            if (session is null || !_authService.IsAuthorizedFor(POS.Domain.Enums.RoleType.Manager, session.Role))
            {
                SetStatusError("Manager sign-in is required for adjustments.");
                return;
            }

            InventoryMovement movement = new(
                id: Guid.NewGuid().ToString("N"),
                branchId: branchId,
                productId: _selectedProductId,
                productVariantId: _selectedVariantId,
                movementType: POS.Domain.Enums.InventoryMovementType.Adjustment,
                quantityDelta: quantityDelta,
                reasonCode: reason,
                sourceDocumentType: "manual_adjustment",
                sourceDocumentId: $"adj-{DateTime.UtcNow:yyyyMMddHHmmss}",
                occurredAtUtc: DateTime.UtcNow);

            await _inventoryService.RecordMovementAsync(movement, cancellationToken).ConfigureAwait(false);
            await _auditService.WriteAsync(
                new AuditWriteRequest(
                    action: "inventory.adjustment",
                    actorUserId: session.UserId,
                    actorRole: session.Role,
                    entityType: "inventory_movement",
                    entityId: movement.Id,
                    details: $"branch={branchId};product={_selectedProductId};variant={_selectedVariantId ?? "-"};delta={quantityDelta};reason={reason}",
                    occurredAtUtc: movement.OccurredAtUtc),
                cancellationToken).ConfigureAwait(false);

            await RefreshInventoryForSelectedProductAsync(cancellationToken).ConfigureAwait(false);

            AdjustmentQuantityInput = string.Empty;
            AdjustmentReasonInput = string.Empty;
            SetStatusInfo("Adjustment recorded.");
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

    private async Task RefreshInventoryForSelectedProductAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_selectedProductId))
        {
            return;
        }

        string branchId = await _settingsService.GetAssignedBranchIdAsync(cancellationToken).ConfigureAwait(false);

        int onHand = await _inventoryService
            .GetOnHandAsync(branchId, _selectedProductId, _selectedVariantId, cancellationToken)
            .ConfigureAwait(false);

        OnHandText = $"On Hand: {onHand}";

        DateTime toUtc = DateTime.UtcNow;
        DateTime fromUtc = toUtc.AddDays(-30);
        IReadOnlyList<InventoryMovement> movements = await _inventoryService
            .GetMovementsAsync(branchId, fromUtc, toUtc, cancellationToken)
            .ConfigureAwait(false);

        RecentMovements.Clear();
        foreach (InventoryMovement movement in movements
                     .Where(movement => movement.ProductId == _selectedProductId &&
                                        string.Equals(movement.ProductVariantId, _selectedVariantId, StringComparison.Ordinal))
                     .Take(20))
        {
            string sign = movement.QuantityDelta > 0 ? "+" : string.Empty;
            RecentMovements.Add(new InventoryMovementItemViewModel(
                movement.OccurredAtUtc.ToLocalTime().ToString("g"),
                movement.MovementType.ToString(),
                $"{sign}{movement.QuantityDelta}",
                string.IsNullOrWhiteSpace(movement.ReasonCode) ? "-" : movement.ReasonCode!));
        }
    }

    private void SetStatusInfo(string message)
    {
        StatusMessage = message;
        HasStatusError = false;
    }

    private void SetStatusError(string message)
    {
        StatusMessage = string.IsNullOrWhiteSpace(message) ? "Inventory operation failed." : message;
        HasStatusError = true;
    }
}

/// <summary>
/// Bindable inventory movement item for history list.
/// </summary>
/// <param name="OccurredText">Local timestamp text.</param>
/// <param name="TypeText">Movement type text.</param>
/// <param name="QuantityDeltaText">Signed quantity text.</param>
/// <param name="ReasonText">Reason text.</param>
public sealed record InventoryMovementItemViewModel(
    string OccurredText,
    string TypeText,
    string QuantityDeltaText,
    string ReasonText);

/// <summary>
/// Placeholder view model for the reports page.
/// </summary>
public sealed partial class ReportsPageViewModel : PageViewModelBase
{
    private readonly IReportService _reportService;
    private readonly ISettingsService _settingsService;
    private readonly IReportExportService _reportExportService;
    private readonly IInventoryService _inventoryService;
    private readonly IAuthService _authService;
    private readonly ISalesService _salesService;

    private DateTime _reportDate = DateTime.Today;
    private string _searchText = string.Empty;
    private bool _includeVoidedSales = true;
    private bool _includeRefundedSales = true;
    private bool _isBusy;
    private string _statusMessage = "Ready to load reports.";
    private bool _hasStatusError;

    private string _grossSalesText = "USD 0.00";
    private string _taxText = "USD 0.00";
    private string _netSalesText = "USD 0.00";
    private string _completedSalesCountText = "0";
    private string _voidedSalesCountText = "0";
    private string _refundedSalesCountText = "0";
    private string _cashPaymentsTotalText = "USD 0.00";
    private string _manualCardPaymentsTotalText = "USD 0.00";
    private string _cashPaymentsCountText = "0";
    private string _manualCardPaymentsCountText = "0";

    private string _inventoryDistinctProductsText = "0";
    private string _inventoryMovementCountText = "0";
    private string _inventoryNetDeltaText = "0";
    private string _saleActionSaleIdInput = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportsPageViewModel"/> class.
    /// </summary>
    /// <param name="reportService">Report service.</param>
    /// <param name="settingsService">Settings service.</param>
    /// <param name="reportExportService">Report export service.</param>
    /// <param name="inventoryService">Inventory service for low-stock rows.</param>
    /// <param name="authService">Authentication service for manager access checks.</param>
    /// <param name="salesService">Sales service for void/refund actions.</param>
    /// <exception cref="ArgumentNullException">
    /// Thrown when required dependencies are <see langword="null"/>.
    /// </exception>
    public ReportsPageViewModel(
        IReportService reportService,
        ISettingsService settingsService,
        IReportExportService reportExportService,
        IInventoryService inventoryService,
        IAuthService authService,
        ISalesService salesService)
    {
        _reportService = reportService ?? throw new ArgumentNullException(nameof(reportService));
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _reportExportService = reportExportService ?? throw new ArgumentNullException(nameof(reportExportService));
        _inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _salesService = salesService ?? throw new ArgumentNullException(nameof(salesService));
    }

    /// <summary>
    /// Gets low-stock rows for report rendering.
    /// </summary>
    public ObservableCollection<LowStockReportItemViewModel> LowStockItems { get; } = [];

    /// <summary>
    /// Gets or sets report date (local date component).
    /// </summary>
    public DateTime ReportDate
    {
        get => _reportDate;
        set => SetProperty(ref _reportDate, value);
    }

    /// <summary>
    /// Gets or sets free-text report search term.
    /// </summary>
    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether voided sales are included.
    /// </summary>
    public bool IncludeVoidedSales
    {
        get => _includeVoidedSales;
        set => SetProperty(ref _includeVoidedSales, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether refunded sales are included.
    /// </summary>
    public bool IncludeRefundedSales
    {
        get => _includeRefundedSales;
        set => SetProperty(ref _includeRefundedSales, value);
    }

    /// <summary>
    /// Gets a value indicating whether report loading is currently running.
    /// </summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    /// <summary>
    /// Gets status message text.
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
    /// Gets gross sales display text.
    /// </summary>
    public string GrossSalesText
    {
        get => _grossSalesText;
        private set => SetProperty(ref _grossSalesText, value);
    }

    /// <summary>
    /// Gets sales tax display text.
    /// </summary>
    public string TaxText
    {
        get => _taxText;
        private set => SetProperty(ref _taxText, value);
    }

    /// <summary>
    /// Gets net sales display text.
    /// </summary>
    public string NetSalesText
    {
        get => _netSalesText;
        private set => SetProperty(ref _netSalesText, value);
    }

    /// <summary>
    /// Gets completed sales count display text.
    /// </summary>
    public string CompletedSalesCountText
    {
        get => _completedSalesCountText;
        private set => SetProperty(ref _completedSalesCountText, value);
    }

    /// <summary>
    /// Gets voided sales count display text.
    /// </summary>
    public string VoidedSalesCountText
    {
        get => _voidedSalesCountText;
        private set => SetProperty(ref _voidedSalesCountText, value);
    }

    /// <summary>
    /// Gets refunded sales count display text.
    /// </summary>
    public string RefundedSalesCountText
    {
        get => _refundedSalesCountText;
        private set => SetProperty(ref _refundedSalesCountText, value);
    }

    /// <summary>
    /// Gets cash payments total display text.
    /// </summary>
    public string CashPaymentsTotalText
    {
        get => _cashPaymentsTotalText;
        private set => SetProperty(ref _cashPaymentsTotalText, value);
    }

    /// <summary>
    /// Gets manual card payments total display text.
    /// </summary>
    public string ManualCardPaymentsTotalText
    {
        get => _manualCardPaymentsTotalText;
        private set => SetProperty(ref _manualCardPaymentsTotalText, value);
    }

    /// <summary>
    /// Gets cash payments count display text.
    /// </summary>
    public string CashPaymentsCountText
    {
        get => _cashPaymentsCountText;
        private set => SetProperty(ref _cashPaymentsCountText, value);
    }

    /// <summary>
    /// Gets manual card payments count display text.
    /// </summary>
    public string ManualCardPaymentsCountText
    {
        get => _manualCardPaymentsCountText;
        private set => SetProperty(ref _manualCardPaymentsCountText, value);
    }

    /// <summary>
    /// Gets inventory distinct products display text.
    /// </summary>
    public string InventoryDistinctProductsText
    {
        get => _inventoryDistinctProductsText;
        private set => SetProperty(ref _inventoryDistinctProductsText, value);
    }

    /// <summary>
    /// Gets inventory movement count display text.
    /// </summary>
    public string InventoryMovementCountText
    {
        get => _inventoryMovementCountText;
        private set => SetProperty(ref _inventoryMovementCountText, value);
    }

    /// <summary>
    /// Gets inventory net quantity delta display text.
    /// </summary>
    public string InventoryNetDeltaText
    {
        get => _inventoryNetDeltaText;
        private set => SetProperty(ref _inventoryNetDeltaText, value);
    }

    /// <summary>
    /// Gets or sets sale ID input used by manager sale actions.
    /// </summary>
    public string SaleActionSaleIdInput
    {
        get => _saleActionSaleIdInput;
        set => SetProperty(ref _saleActionSaleIdInput, value);
    }

    /// <inheritdoc />
    public override string Title => "Reports";

    /// <inheritdoc />
    public override string Description => "Sales and inventory reports.";

    /// <summary>
    /// Loads report data for current filters.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        return RefreshAsync(cancellationToken);
    }

    /// <summary>
    /// Refreshes report data for selected date and filter toggles.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            AuthSession? managerSession = await GetManagerSessionAsync(cancellationToken).ConfigureAwait(false);
            if (managerSession is null)
            {
                return;
            }

            (ReportFilter filter, string currencyCode, SalesReportSnapshot sales, InventoryReportSnapshot inventory, IReadOnlyList<LowStockItemSnapshot> lowStockItems) =
                await LoadReportDataAsync(cancellationToken).ConfigureAwait(false);
            _ = filter;
            _ = currencyCode;
            _ = managerSession;
            ApplyReportSnapshots(sales, inventory, lowStockItems);

            SetStatusInfo("Reports updated.");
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

    /// <summary>
    /// Exports current report snapshots to a local CSV file.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Exported file path on success; otherwise <see langword="null"/>.</returns>
    public async Task<string?> ExportCsvAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return null;
        }

        try
        {
            IsBusy = true;
            AuthSession? managerSession = await GetManagerSessionAsync(cancellationToken).ConfigureAwait(false);
            if (managerSession is null)
            {
                return null;
            }

            (ReportFilter filter, string currencyCode, SalesReportSnapshot sales, InventoryReportSnapshot inventory, IReadOnlyList<LowStockItemSnapshot> lowStockItems) =
                await LoadReportDataAsync(cancellationToken).ConfigureAwait(false);
            _ = managerSession;
            ApplyReportSnapshots(sales, inventory, lowStockItems);

            DailyReportExportRequest request = new(
                reportDateLocal: ReportDate,
                filter: filter,
                currencyCode: currencyCode,
                salesSummary: sales,
                inventorySummary: inventory,
                lowStockItems: lowStockItems);

            ReportExportResult exportResult = await _reportExportService
                .ExportDailySummaryCsvAsync(request, cancellationToken)
                .ConfigureAwait(false);

            SetStatusInfo($"Report exported: {exportResult.FileName}");
            return exportResult.FilePath;
        }
        catch (Exception ex)
        {
            SetStatusError(ex.Message);
            return null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Voids the specified sale using manager authorization rules.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns><see langword="true"/> when sale was voided successfully.</returns>
    public async Task<bool> VoidSaleAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        string saleId = SaleActionSaleIdInput.Trim();
        if (saleId.Length == 0)
        {
            SetStatusError("Enter a sale ID for void/refund actions.");
            return false;
        }

        try
        {
            IsBusy = true;
            AuthSession? managerSession = await GetManagerSessionAsync(cancellationToken).ConfigureAwait(false);
            if (managerSession is null)
            {
                return false;
            }

            await _salesService
                .VoidAsync(saleId, managerSession.UserId, DateTime.UtcNow, cancellationToken)
                .ConfigureAwait(false);
            SetStatusInfo($"Sale voided: {saleId}");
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
    /// Marks the specified sale as fully refunded.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns><see langword="true"/> when refund state was applied successfully.</returns>
    public async Task<bool> MarkSaleFullyRefundedAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return false;
        }

        string saleId = SaleActionSaleIdInput.Trim();
        if (saleId.Length == 0)
        {
            SetStatusError("Enter a sale ID for void/refund actions.");
            return false;
        }

        try
        {
            IsBusy = true;
            AuthSession? managerSession = await GetManagerSessionAsync(cancellationToken).ConfigureAwait(false);
            if (managerSession is null)
            {
                return false;
            }

            await _salesService
                .MarkRefundedAsync(saleId, isFullyRefunded: true, managerSession.UserId, cancellationToken)
                .ConfigureAwait(false);
            SetStatusInfo($"Sale marked fully refunded: {saleId}");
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

    private async Task<(ReportFilter Filter, string CurrencyCode, SalesReportSnapshot Sales, InventoryReportSnapshot Inventory, IReadOnlyList<LowStockItemSnapshot> LowStockItems)> LoadReportDataAsync(
        CancellationToken cancellationToken)
    {
        DateTime fromUtc = ToUtcStartOfDay(ReportDate);
        DateTime toUtc = ToUtcEndOfDay(ReportDate);
        string branchId = await _settingsService.GetAssignedBranchIdAsync(cancellationToken).ConfigureAwait(false);
        string registerId = await _settingsService.GetAssignedRegisterIdAsync(cancellationToken).ConfigureAwait(false);

        ReportFilter filter = new(
            fromUtc,
            toUtc,
            branchId: branchId,
            registerId: registerId,
            includeVoidedSales: IncludeVoidedSales,
            includeRefundedSales: IncludeRefundedSales,
            searchText: SearchText);

        string currencyCode = await _settingsService.GetCurrencyCodeAsync(cancellationToken).ConfigureAwait(false);
        SalesReportSnapshot sales = await _reportService
            .GetSalesSummaryAsync(filter, currencyCode, cancellationToken)
            .ConfigureAwait(false);
        InventoryReportSnapshot inventory = await _reportService
            .GetInventorySummaryAsync(filter, cancellationToken)
            .ConfigureAwait(false);
        IReadOnlyList<LowStockItemSnapshot> lowStockItems = await _inventoryService
            .GetLowStockAsync(branchId, 50, cancellationToken)
            .ConfigureAwait(false);

        return (filter, currencyCode, sales, inventory, lowStockItems);
    }

    private void ApplyReportSnapshots(
        SalesReportSnapshot sales,
        InventoryReportSnapshot inventory,
        IReadOnlyList<LowStockItemSnapshot> lowStockItems)
    {
        GrossSalesText = FormatMoney(sales.GrossSales);
        TaxText = FormatMoney(sales.TaxTotal);
        NetSalesText = FormatMoney(sales.NetSales);
        CompletedSalesCountText = sales.CompletedSaleCount.ToString();
        VoidedSalesCountText = sales.VoidedSaleCount.ToString();
        RefundedSalesCountText = sales.RefundedSaleCount.ToString();
        CashPaymentsTotalText = FormatMoney(sales.CashPaymentTotal);
        ManualCardPaymentsTotalText = FormatMoney(sales.ManualCardPaymentTotal);
        CashPaymentsCountText = sales.CashPaymentCount.ToString();
        ManualCardPaymentsCountText = sales.ManualCardPaymentCount.ToString();

        InventoryDistinctProductsText = inventory.DistinctProductCount.ToString();
        InventoryMovementCountText = inventory.TotalMovementCount.ToString();
        InventoryNetDeltaText = inventory.NetQuantityDelta.ToString();

        LowStockItems.Clear();
        foreach (LowStockItemSnapshot item in lowStockItems)
        {
            LowStockItems.Add(new LowStockReportItemViewModel(
                item.ProductId,
                item.Sku,
                item.Name,
                item.OnHand.ToString(),
                item.Threshold.ToString()));
        }
    }

    private static DateTime ToUtcStartOfDay(DateTime localDate)
    {
        DateTime local = DateTime.SpecifyKind(localDate.Date, DateTimeKind.Local);
        return local.ToUniversalTime();
    }

    private static DateTime ToUtcEndOfDay(DateTime localDate)
    {
        DateTime local = DateTime.SpecifyKind(localDate.Date.AddDays(1).AddTicks(-1), DateTimeKind.Local);
        return local.ToUniversalTime();
    }

    private static string FormatMoney(Money money)
    {
        decimal major = money.ToMajor();
        return $"{money.CurrencyCode} {major:0.00}";
    }

    private async Task<AuthSession?> GetManagerSessionAsync(CancellationToken cancellationToken)
    {
        AuthSession? session = await _authService.GetCurrentSessionAsync(cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            SetStatusError("Sign in is required to access reports.");
            return null;
        }

        if (!_authService.IsAuthorizedFor(POS.Domain.Enums.RoleType.Manager, session.Role))
        {
            SetStatusError("Manager sign-in is required to access reports.");
            return null;
        }

        return session;
    }

    private void SetStatusInfo(string message)
    {
        StatusMessage = message;
        HasStatusError = false;
    }

    private void SetStatusError(string message)
    {
        StatusMessage = string.IsNullOrWhiteSpace(message) ? "Unable to load reports." : message;
        HasStatusError = true;
    }
}

/// <summary>
/// Bindable low-stock row for reports UI.
/// </summary>
/// <param name="ProductId">Product identifier.</param>
/// <param name="Sku">SKU value.</param>
/// <param name="Name">Display name.</param>
/// <param name="OnHandText">On-hand quantity text.</param>
/// <param name="ThresholdText">Threshold quantity text.</param>
public sealed record LowStockReportItemViewModel(
    string ProductId,
    string Sku,
    string Name,
    string OnHandText,
    string ThresholdText);

/// <summary>
/// Placeholder view model for the settings page.
/// </summary>
public sealed partial class SettingsPageViewModel : PageViewModelBase
{
    private const string DefaultAssignedBranchId = "branch-default";
    private const string DefaultAssignedRegisterId = "register-default";
    private const string DefaultReceiptHeader = "OFFLINE POS RECEIPT";
    private const string DefaultReceiptFooter = "Thank you.";
    private const int MaxReceiptLineLength = 80;
    private const int MaxAssignmentIdentifierLength = 64;

    private readonly ISettingsService _settingsService;
    private readonly IAuthService _authService;
    private readonly IDatabaseBackupService _databaseBackupService;

    private string _currencyCode = "USD";
    private string _taxCode = "VAT";
    private string _taxRateBasisPoints = "500";
    private bool _isTaxInclusive;
    private string _assignedBranchId = DefaultAssignedBranchId;
    private string _assignedRegisterId = DefaultAssignedRegisterId;
    private string _receiptHeader = DefaultReceiptHeader;
    private string _receiptFooter = DefaultReceiptFooter;
    private bool _isBusy;
    private string _statusMessage = "Ready.";
    private bool _hasStatusError;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsPageViewModel"/> class.
    /// </summary>
    /// <param name="settingsService">Settings service.</param>
    /// <param name="authService">Authentication service.</param>
    /// <param name="databaseBackupService">Database backup service.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="settingsService"/> is <see langword="null"/>.</exception>
    public SettingsPageViewModel(
        ISettingsService settingsService,
        IAuthService authService,
        IDatabaseBackupService databaseBackupService)
    {
        _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
        _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        _databaseBackupService = databaseBackupService ?? throw new ArgumentNullException(nameof(databaseBackupService));
    }

    /// <summary>
    /// Gets or sets currency code.
    /// </summary>
    public string CurrencyCode
    {
        get => _currencyCode;
        set => SetProperty(ref _currencyCode, value);
    }

    /// <summary>
    /// Gets or sets default tax code.
    /// </summary>
    public string TaxCode
    {
        get => _taxCode;
        set => SetProperty(ref _taxCode, value);
    }

    /// <summary>
    /// Gets or sets default tax rate in basis points.
    /// </summary>
    public string TaxRateBasisPoints
    {
        get => _taxRateBasisPoints;
        set => SetProperty(ref _taxRateBasisPoints, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether prices are tax inclusive.
    /// </summary>
    public bool IsTaxInclusive
    {
        get => _isTaxInclusive;
        set => SetProperty(ref _isTaxInclusive, value);
    }

    /// <summary>
    /// Gets or sets assigned branch identifier for this device/register.
    /// </summary>
    public string AssignedBranchId
    {
        get => _assignedBranchId;
        set => SetProperty(ref _assignedBranchId, value);
    }

    /// <summary>
    /// Gets or sets assigned register identifier for this device/register.
    /// </summary>
    public string AssignedRegisterId
    {
        get => _assignedRegisterId;
        set => SetProperty(ref _assignedRegisterId, value);
    }

    /// <summary>
    /// Gets or sets receipt header text.
    /// </summary>
    public string ReceiptHeader
    {
        get => _receiptHeader;
        set => SetProperty(ref _receiptHeader, value);
    }

    /// <summary>
    /// Gets or sets receipt footer text.
    /// </summary>
    public string ReceiptFooter
    {
        get => _receiptFooter;
        set => SetProperty(ref _receiptFooter, value);
    }

    /// <summary>
    /// Gets a value indicating whether save/load operation is running.
    /// </summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    /// <summary>
    /// Gets status message text.
    /// </summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>
    /// Gets a value indicating whether status is an error.
    /// </summary>
    public bool HasStatusError
    {
        get => _hasStatusError;
        private set => SetProperty(ref _hasStatusError, value);
    }

    /// <inheritdoc />
    public override string Title => "Settings";

    /// <inheritdoc />
    public override string Description => "App and register configuration.";

    /// <summary>
    /// Loads persisted settings into bindable fields.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            CurrencyCode = await _settingsService.GetCurrencyCodeAsync(cancellationToken).ConfigureAwait(false);

            TaxRule? taxRule = await _settingsService.GetDefaultTaxRuleAsync(cancellationToken).ConfigureAwait(false);
            if (taxRule is not null)
            {
                TaxCode = taxRule.TaxCode;
                TaxRateBasisPoints = taxRule.RateBasisPoints.ToString();
                IsTaxInclusive = taxRule.IsInclusive;
            }

            AssignedBranchId = await _settingsService.GetAssignedBranchIdAsync(cancellationToken).ConfigureAwait(false);
            AssignedRegisterId = await _settingsService.GetAssignedRegisterIdAsync(cancellationToken).ConfigureAwait(false);

            ReceiptHeader = await _settingsService.GetReceiptHeaderAsync(cancellationToken).ConfigureAwait(false)
                ?? DefaultReceiptHeader;
            ReceiptFooter = await _settingsService.GetReceiptFooterAsync(cancellationToken).ConfigureAwait(false)
                ?? DefaultReceiptFooter;

            SetStatusInfo("Settings loaded.");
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

    /// <summary>
    /// Persists current settings values.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public async Task SaveAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        string currency = CurrencyCode.Trim().ToUpperInvariant();
        if (currency.Length != 3 || !currency.All(char.IsLetter))
        {
            SetStatusError("Currency code must be a 3-letter value.");
            return;
        }

        string taxCode = TaxCode.Trim();
        if (taxCode.Length == 0)
        {
            SetStatusError("Tax code is required.");
            return;
        }

        if (!int.TryParse(TaxRateBasisPoints, out int rateBps) || rateBps < 0 || rateBps > 100_000)
        {
            SetStatusError("Tax rate must be an integer between 0 and 100000.");
            return;
        }

        string assignedBranchId = NormalizeRequiredIdentifier(AssignedBranchId, "Assigned branch ID");
        if (assignedBranchId.Length is 0)
        {
            return;
        }

        string assignedRegisterId = NormalizeRequiredIdentifier(AssignedRegisterId, "Assigned register ID");
        if (assignedRegisterId.Length is 0)
        {
            return;
        }

        string receiptHeader = NormalizeRequiredLine(ReceiptHeader, "Receipt header");
        if (receiptHeader.Length is 0)
        {
            return;
        }

        string receiptFooter = NormalizeRequiredLine(ReceiptFooter, "Receipt footer");
        if (receiptFooter.Length is 0)
        {
            return;
        }

        try
        {
            IsBusy = true;
            AuthSession? managerSession = await GetManagerSessionAsync(cancellationToken).ConfigureAwait(false);
            if (managerSession is null)
            {
                return;
            }
            _ = managerSession;

            await _settingsService.SetAsync(new AppSetting(
                Guid.NewGuid().ToString("N"),
                "global",
                null,
                "currency.code",
                currency), cancellationToken).ConfigureAwait(false);

            await _settingsService.SetAsync(new AppSetting(
                Guid.NewGuid().ToString("N"),
                "global",
                null,
                "tax.default.code",
                taxCode), cancellationToken).ConfigureAwait(false);

            await _settingsService.SetAsync(new AppSetting(
                Guid.NewGuid().ToString("N"),
                "global",
                null,
                "tax.default.rate_bps",
                rateBps.ToString()), cancellationToken).ConfigureAwait(false);

            await _settingsService.SetAsync(new AppSetting(
                Guid.NewGuid().ToString("N"),
                "global",
                null,
                "tax.default.inclusive",
                IsTaxInclusive ? "true" : "false"), cancellationToken).ConfigureAwait(false);

            await _settingsService.SetAsync(new AppSetting(
                Guid.NewGuid().ToString("N"),
                "global",
                null,
                "assignment.branch_id",
                assignedBranchId), cancellationToken).ConfigureAwait(false);

            await _settingsService.SetAsync(new AppSetting(
                Guid.NewGuid().ToString("N"),
                "global",
                null,
                "assignment.register_id",
                assignedRegisterId), cancellationToken).ConfigureAwait(false);

            await _settingsService.SetAsync(new AppSetting(
                Guid.NewGuid().ToString("N"),
                "global",
                null,
                "receipt.header",
                receiptHeader), cancellationToken).ConfigureAwait(false);

            await _settingsService.SetAsync(new AppSetting(
                Guid.NewGuid().ToString("N"),
                "global",
                null,
                "receipt.footer",
                receiptFooter), cancellationToken).ConfigureAwait(false);

            SetStatusInfo("Settings saved.");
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

    /// <summary>
    /// Creates a local backup copy of SQLite database files.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Backup directory path when successful; otherwise <see langword="null"/>.</returns>
    public async Task<string?> CreateBackupAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return null;
        }

        try
        {
            IsBusy = true;
            AuthSession? managerSession = await GetManagerSessionAsync(cancellationToken).ConfigureAwait(false);
            if (managerSession is null)
            {
                return null;
            }

            _ = managerSession;
            DatabaseBackupResult result = await _databaseBackupService
                .CreateBackupAsync(cancellationToken)
                .ConfigureAwait(false);

            SetStatusInfo($"Backup created: {Path.GetFileName(result.BackupDirectory)}");
            return result.BackupDirectory;
        }
        catch (Exception ex)
        {
            SetStatusError(ex.Message);
            return null;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Signs out current session.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    public async Task SignOutAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await _authService.SignOutAsync(cancellationToken).ConfigureAwait(false);
            SetStatusInfo("Signed out.");
        }
        catch (Exception ex)
        {
            SetStatusError(ex.Message);
        }
    }

    private void SetStatusInfo(string message)
    {
        StatusMessage = message;
        HasStatusError = false;
    }

    private void SetStatusError(string message)
    {
        StatusMessage = string.IsNullOrWhiteSpace(message) ? "Settings operation failed." : message;
        HasStatusError = true;
    }

    private string NormalizeRequiredLine(string value, string label)
    {
        string normalized = value.Trim();
        if (normalized.Length == 0)
        {
            SetStatusError($"{label} is required.");
            return string.Empty;
        }

        if (normalized.Length > MaxReceiptLineLength)
        {
            SetStatusError($"{label} must be {MaxReceiptLineLength} characters or fewer.");
            return string.Empty;
        }

        return normalized;
    }

    private string NormalizeRequiredIdentifier(string value, string label)
    {
        string normalized = value.Trim();
        if (normalized.Length == 0)
        {
            SetStatusError($"{label} is required.");
            return string.Empty;
        }

        if (normalized.Length > MaxAssignmentIdentifierLength)
        {
            SetStatusError($"{label} must be {MaxAssignmentIdentifierLength} characters or fewer.");
            return string.Empty;
        }

        return normalized;
    }

    private async Task<AuthSession?> GetManagerSessionAsync(CancellationToken cancellationToken)
    {
        AuthSession? session = await _authService.GetCurrentSessionAsync(cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            SetStatusError("Sign in is required to change settings.");
            return null;
        }

        if (!_authService.IsAuthorizedFor(POS.Domain.Enums.RoleType.Manager, session.Role))
        {
            SetStatusError("Manager sign-in is required to change settings.");
            return null;
        }

        return session;
    }
}
