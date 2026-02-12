// -----------------------------------------------------------------------------
// File: ViewModels/CheckoutPageViewModelTests.cs
// Purpose: Verifies CheckoutPageViewModel checkout validation and finalize flow.
// Scope: Step 24 baseline viewmodel test coverage for checkout workflows.
// -----------------------------------------------------------------------------

using POS.App.ViewModels;
using POS.Application.Abstractions;
using POS.Application.DTOs;
using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Domain.ValueObjects;
using Xunit;

namespace POS.App.Tests.ViewModels;

/// <summary>
/// Tests for <see cref="CheckoutPageViewModel"/>.
/// </summary>
public sealed class CheckoutPageViewModelTests
{
    /// <summary>
    /// Verifies payment-method selection toggles manual-card UI state.
    /// </summary>
    [Fact]
    public void PaymentMethod_WhenChanged_ShouldToggleIsManualCardSelected()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        Assert.False(viewModel.IsManualCardSelected);

        viewModel.PaymentMethod = "Manual Card";
        Assert.True(viewModel.IsManualCardSelected);

        viewModel.PaymentMethod = "Cash";
        Assert.False(viewModel.IsManualCardSelected);
    }

    /// <summary>
    /// Verifies initialize loads line items and summary values from cart snapshot.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenSnapshotHasVariantAndMultipleItems_ShouldPopulateFormattedFields()
    {
        var cartService = new FakeCartService(FakeCartService.BuildVariantAndMultiItemSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        await viewModel.InitializeAsync();

        Assert.Equal(2, viewModel.CheckoutLines.Count);
        Assert.Equal("product-1", viewModel.CheckoutLines[0].Title);
        Assert.Equal("Qty: 2", viewModel.CheckoutLines[0].QuantityText);
        Assert.Equal("USD 21.00", viewModel.CheckoutLines[0].LineTotalText);

        Assert.Equal("product-2 (VAR-L)", viewModel.CheckoutLines[1].Title);
        Assert.Equal("Qty: 1", viewModel.CheckoutLines[1].QuantityText);
        Assert.Equal("USD 5.25", viewModel.CheckoutLines[1].LineTotalText);

        Assert.Equal("USD 25.00", viewModel.SubtotalText);
        Assert.Equal("USD 1.25", viewModel.TaxText);
        Assert.Equal("USD 26.25", viewModel.TotalText);
        Assert.Equal("3 items", viewModel.ItemCountText);
    }

    /// <summary>
    /// Verifies initialize keeps singular item-count wording for one-item carts.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenSnapshotHasSingleItem_ShouldUseSingularItemCount()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        await viewModel.InitializeAsync();

        Assert.Equal("USD 10.00", viewModel.SubtotalText);
        Assert.Equal("USD 0.50", viewModel.TaxText);
        Assert.Equal("USD 10.50", viewModel.TotalText);
        Assert.Equal("1 item", viewModel.ItemCountText);
        Assert.Single(viewModel.CheckoutLines);
    }

    /// <summary>
    /// Verifies initialize propagates snapshot-load exceptions and preserves default view state.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenGetSnapshotThrows_ShouldPropagateExceptionAndKeepDefaults()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot())
        {
            GetSnapshotException = new InvalidOperationException("snapshot load failed")
        };
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => viewModel.InitializeAsync());

        Assert.Equal("snapshot load failed", ex.Message);
        Assert.Empty(viewModel.CheckoutLines);
        Assert.Equal("USD 0.00", viewModel.SubtotalText);
        Assert.Equal("USD 0.00", viewModel.TaxText);
        Assert.Equal("USD 0.00", viewModel.TotalText);
        Assert.Equal("0 items", viewModel.ItemCountText);
        Assert.Equal("Ready to checkout.", viewModel.StatusMessage);
        Assert.False(viewModel.HasStatusError);
    }

    /// <summary>
    /// Verifies initialize propagates snapshot-load cancellation and preserves default state.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenGetSnapshotIsCanceled_ShouldPropagateCancellationAndKeepDefaults()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot())
        {
            GetSnapshotException = new OperationCanceledException("snapshot canceled")
        };
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        OperationCanceledException ex = await Assert.ThrowsAsync<OperationCanceledException>(
            () => viewModel.InitializeAsync());

        Assert.Equal("snapshot canceled", ex.Message);
        Assert.Empty(viewModel.CheckoutLines);
        Assert.Equal("USD 0.00", viewModel.SubtotalText);
        Assert.Equal("USD 0.00", viewModel.TaxText);
        Assert.Equal("USD 0.00", viewModel.TotalText);
        Assert.Equal("0 items", viewModel.ItemCountText);
        Assert.Equal("Ready to checkout.", viewModel.StatusMessage);
        Assert.False(viewModel.HasStatusError);
    }

    /// <summary>
    /// Verifies checkout fails fast when cart is empty.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenCartIsEmpty_ShouldSetErrorAndSkipFinalize()
    {
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Cart is empty.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
    }

    /// <summary>
    /// Verifies manual-card checkout requires a non-empty reference.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenManualCardReferenceMissing_ShouldSetError()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter)
        {
            PaymentMethod = "Manual Card",
            PaymentReference = "   "
        };

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Manual card reference is required.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.FinalizeCallCount);
    }

    /// <summary>
    /// Verifies checkout requires an active signed-in session.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenNoActiveSession_ShouldSetErrorAndSkipFinalize()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(session: null);
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("No active session. Please sign in again.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
    }

    /// <summary>
    /// Verifies checkout validates customer identifier length before finalization.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenCustomerIdExceedsLimit_ShouldSetErrorAndSkipFinalize()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter)
        {
            CustomerIdInput = new string('C', 65)
        };

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Customer ID must be 64 characters or fewer.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
    }

    /// <summary>
    /// Verifies checkout validates customer display-name length before finalization.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenCustomerNameExceedsLimit_ShouldSetErrorAndSkipFinalize()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter)
        {
            CustomerDisplayNameInput = new string('N', 121)
        };

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Customer name must be 120 characters or fewer.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
    }

    /// <summary>
    /// Verifies customer name-only checkout generates customer ID and clears inputs on success.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WithCustomerNameOnly_ShouldGenerateCustomerIdAndClearInputs()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-1001",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-1"])
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService
        {
            AssignedBranchId = "branch-02",
            AssignedRegisterId = "register-07",
            DefaultTaxRule = new TaxRule("VAT", 500, false)
        };

        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = false
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter)
        {
            CustomerDisplayNameInput = " Alice Johnson "
        };

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-1001", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.Contains("Sale completed: sale-1001", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("receipt printer unavailable", viewModel.StatusMessage, StringComparison.Ordinal);

        Assert.NotNull(salesService.LastCheckoutRequest);
        Assert.Equal("branch-02", salesService.LastCheckoutRequest!.BranchId);
        Assert.Equal("register-07", salesService.LastCheckoutRequest.RegisterId);
        Assert.Equal("cashier-1", salesService.LastCheckoutRequest.CashierUserId);
        Assert.Equal("Alice Johnson", salesService.LastCheckoutRequest.CustomerDisplayName);
        Assert.NotNull(salesService.LastCheckoutRequest.CustomerId);
        Assert.StartsWith("customer-", salesService.LastCheckoutRequest.CustomerId!, StringComparison.Ordinal);

        Assert.Equal(1, cartService.ClearCallCount);
        Assert.Empty(viewModel.CustomerIdInput);
        Assert.Empty(viewModel.CustomerDisplayNameInput);
        Assert.Equal("USD 0.00", viewModel.TotalText);
        Assert.Equal("0 items", viewModel.ItemCountText);
    }

    /// <summary>
    /// Verifies checkout line tax fields fall back to VAT/0/non-inclusive when default tax is unavailable.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenDefaultTaxRuleMissing_ShouldUseVatZeroTaxDefaults()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-tax-default",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 0,
                totalMinor: 1000,
                paidMinor: 1000,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-tax-default"])
        };
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService
        {
            DefaultTaxRule = null
        };
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = false
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-tax-default", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.NotNull(salesService.LastCheckoutRequest);
        CheckoutLineRequest line = Assert.Single(salesService.LastCheckoutRequest!.Lines);
        Assert.Equal("VAT", line.TaxCode);
        Assert.Equal(0, line.TaxRateBasisPoints);
        Assert.False(line.IsTaxInclusive);
    }

    /// <summary>
    /// Verifies checkout fails when default tax-rule lookup throws and no sale is finalized.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenDefaultTaxRuleLookupThrows_ShouldSetErrorAndSkipFinalize()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService
        {
            GetDefaultTaxRuleException = new InvalidOperationException("tax settings unavailable")
        };
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("tax settings unavailable", viewModel.StatusMessage);
        Assert.Equal(0, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies checkout uses fallback error text when default tax-rule lookup throws with blank message.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenDefaultTaxRuleLookupThrowsBlankMessage_ShouldUseFallbackError()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService
        {
            GetDefaultTaxRuleException = new InvalidOperationException(" ")
        };
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Checkout failed.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies checkout fails when assigned-branch lookup throws and no sale is finalized.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenAssignedBranchLookupThrows_ShouldSetErrorAndSkipFinalize()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService
        {
            GetAssignedBranchIdException = new InvalidOperationException("branch assignment unavailable")
        };
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("branch assignment unavailable", viewModel.StatusMessage);
        Assert.Equal(0, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies checkout uses fallback error text when assigned-register lookup throws with blank message.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenAssignedRegisterLookupThrowsBlankMessage_ShouldUseFallbackError()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService
        {
            GetAssignedRegisterIdException = new InvalidOperationException(" ")
        };
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Checkout failed.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies successful print path appends job-id status and submits printable content.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenPrintSucceeds_ShouldIncludePrintJobInStatus()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-2002",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-2"])
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService
        {
            ReceiptHeader = "CUSTOM HEADER",
            ReceiptFooter = "CUSTOM FOOTER"
        };

        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true,
            NextPrintResult = ReceiptPrintResult.Success("job-99")
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter)
        {
            PaymentMethod = "Manual Card",
            PaymentReference = "CARD-REF-001",
            CustomerIdInput = "cust-1",
            CustomerDisplayNameInput = "Bob"
        };

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-2002", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.Contains("receipt print job: job-99", viewModel.StatusMessage, StringComparison.Ordinal);

        Assert.Equal(1, receiptPrinter.PrintCallCount);
        Assert.Equal("sale-2002", receiptPrinter.LastDocumentId);
        Assert.NotNull(receiptPrinter.LastPrintableContent);
        Assert.Contains("CUSTOM HEADER", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
        Assert.Contains("Payment: Manual Card", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
        Assert.Contains("Reference: CARD-REF-001", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
        Assert.Contains("CUSTOM FOOTER", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);

        Assert.NotNull(salesService.LastCheckoutRequest);
        CheckoutPaymentRequest payment = Assert.Single(salesService.LastCheckoutRequest!.Payments);
        Assert.Equal(PaymentMethod.ManualCard, payment.Method);
        Assert.Equal("CARD-REF-001", payment.Reference);
    }

    /// <summary>
    /// Verifies receipt customer section does not duplicate customer ID when it matches display name.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenCustomerIdMatchesDisplayName_ShouldNotPrintDuplicateCustomerIdLine()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-customer-match",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-customer-match"])
        };
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true,
            NextPrintResult = ReceiptPrintResult.Success("job-customer-match")
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter)
        {
            CustomerIdInput = "Alice",
            CustomerDisplayNameInput = " Alice "
        };

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-customer-match", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.NotNull(receiptPrinter.LastPrintableContent);
        Assert.Contains("Customer: Alice", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
        Assert.DoesNotContain("Customer ID:", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies receipt customer section includes both lines when display name and customer ID differ.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenCustomerIdDiffersFromDisplayName_ShouldPrintCustomerAndCustomerIdLines()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-customer-diff",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-customer-diff"])
        };
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true,
            NextPrintResult = ReceiptPrintResult.Success("job-customer-diff")
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter)
        {
            CustomerIdInput = "cust-100",
            CustomerDisplayNameInput = "Robert"
        };

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-customer-diff", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.NotNull(receiptPrinter.LastPrintableContent);
        Assert.Contains("Customer: Robert", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
        Assert.Contains("Customer ID: cust-100", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies checkout with only customer ID keeps that ID and prints a single customer line.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenOnlyCustomerIdProvided_ShouldUseIdWithoutGeneratedReplacement()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-customer-id-only",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-customer-id-only"])
        };
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true,
            NextPrintResult = ReceiptPrintResult.Success("job-customer-id-only")
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter)
        {
            CustomerIdInput = "  cust-900  ",
            CustomerDisplayNameInput = "   "
        };

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-customer-id-only", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.NotNull(salesService.LastCheckoutRequest);
        Assert.Equal("cust-900", salesService.LastCheckoutRequest!.CustomerId);
        Assert.Null(salesService.LastCheckoutRequest.CustomerDisplayName);
        Assert.NotNull(receiptPrinter.LastPrintableContent);
        Assert.Contains("Customer: cust-900", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
        Assert.DoesNotContain("Customer ID:", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
        Assert.DoesNotContain("Customer: customer-", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies successful print path without job ID uses generic printed suffix.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenPrintSucceedsWithoutJobId_ShouldIncludeGenericPrintedSuffix()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-2500",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-2500"])
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true,
            NextPrintResult = ReceiptPrintResult.Success()
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-2500", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.Contains("Sale completed: sale-2500", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("receipt printed", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("receipt print job:", viewModel.StatusMessage, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies failed receipt print attempts still complete checkout and append failure reason.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenPrintFails_ShouldCompleteSaleAndIncludePrintFailureReason()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-3003",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-3"])
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-2", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true,
            NextPrintResult = ReceiptPrintResult.Failure("paper out")
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-3003", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.Contains("Sale completed: sale-3003", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("receipt not printed: paper out", viewModel.StatusMessage, StringComparison.Ordinal);

        Assert.Equal(1, salesService.FinalizeCallCount);
        Assert.Equal(1, cartService.ClearCallCount);
        Assert.Equal(1, receiptPrinter.PrintCallCount);
    }

    /// <summary>
    /// Verifies printable content uses default receipt header/footer when configured values are blank.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenReceiptHeaderFooterAreBlank_ShouldUseDefaultReceiptText()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-3500",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1100,
                changeDueMinor: 50,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-3500"])
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-2", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService
        {
            ReceiptHeader = "   ",
            ReceiptFooter = "   "
        };
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true,
            NextPrintResult = ReceiptPrintResult.Success("job-3500")
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-3500", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.Contains("receipt print job: job-3500", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.NotNull(receiptPrinter.LastPrintableContent);
        Assert.Contains("OFFLINE POS RECEIPT", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
        Assert.Contains("Thank you.", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
        Assert.Contains("Change: USD 0.50", receiptPrinter.LastPrintableContent!, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies print exceptions are converted into receipt-failure suffix while sale completion succeeds.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenPrinterThrows_ShouldCompleteSaleAndIncludeExceptionMessage()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-4004",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-4"])
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-2", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true,
            PrintException = new InvalidOperationException("printer transport error")
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-4004", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.Contains("Sale completed: sale-4004", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("receipt not printed: printer transport error", viewModel.StatusMessage, StringComparison.Ordinal);

        Assert.Equal(1, salesService.FinalizeCallCount);
        Assert.Equal(1, cartService.ClearCallCount);
        Assert.Equal(1, receiptPrinter.PrintCallCount);
    }

    /// <summary>
    /// Verifies cancellation during printer availability check aborts checkout finalization flow cleanup.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenPrinterAvailabilityCheckIsCanceled_ShouldSetErrorAndKeepCart()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-cancel-availability",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-cancel-availability"])
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-4", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailableException = new OperationCanceledException("availability canceled")
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("availability canceled", viewModel.StatusMessage);
        Assert.Equal(1, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies cancellation during print call aborts checkout completion and preserves cart state.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenPrintOperationIsCanceled_ShouldSetErrorAndKeepCart()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-cancel-print",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-cancel-print"])
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-4", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true,
            PrintException = new OperationCanceledException("print canceled")
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("print canceled", viewModel.StatusMessage);
        Assert.Equal(1, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(1, receiptPrinter.PrintCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies printer-availability probe failures still complete checkout and append receipt warning text.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenPrinterAvailabilityCheckThrows_ShouldCompleteSaleAndIncludeExceptionMessage()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-availability-err",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-availability-err"])
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-3", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailableException = new InvalidOperationException("availability probe failed")
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-availability-err", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.Contains("Sale completed: sale-availability-err", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("receipt not printed: availability probe failed", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Equal(1, salesService.FinalizeCallCount);
        Assert.Equal(1, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
    }

    /// <summary>
    /// Verifies receipt-header lookup failures still complete checkout and append receipt warning text.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenReceiptHeaderLookupThrows_ShouldCompleteSaleAndIncludeExceptionMessage()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-header-err",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-header-err"])
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-3", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService
        {
            GetReceiptHeaderException = new InvalidOperationException("receipt header lookup failed")
        };
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Equal("sale-header-err", saleId);
        Assert.False(viewModel.HasStatusError);
        Assert.Contains("Sale completed: sale-header-err", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Contains("receipt not printed: receipt header lookup failed", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Equal(1, salesService.FinalizeCallCount);
        Assert.Equal(1, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
    }

    /// <summary>
    /// Verifies checkout surfaces finalize failures and does not clear the cart.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenFinalizeThrows_ShouldSetErrorAndKeepCart()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            FinalizeHandler = (request, cancellationToken) =>
            {
                _ = request;
                _ = cancellationToken;
                throw new InvalidOperationException("finalize failed");
            }
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-2", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = true
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("finalize failed", viewModel.StatusMessage);
        Assert.Equal(1, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies checkout uses fallback error text when finalize throws with blank message.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenFinalizeThrowsBlankMessage_ShouldUseFallbackError()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var salesService = new FakeSalesService
        {
            FinalizeHandler = (request, cancellationToken) =>
            {
                _ = request;
                _ = cancellationToken;
                throw new InvalidOperationException("   ");
            }
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-2", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter();

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        string? saleId = await viewModel.CompleteCheckoutAsync();

        Assert.Null(saleId);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Checkout failed.", viewModel.StatusMessage);
        Assert.Equal(1, salesService.FinalizeCallCount);
        Assert.Equal(0, cartService.ClearCallCount);
        Assert.Equal(0, receiptPrinter.PrintCallCount);
    }

    /// <summary>
    /// Verifies concurrent checkout invocation is ignored while the first call is in progress.
    /// </summary>
    [Fact]
    public async Task CompleteCheckoutAsync_WhenAlreadyBusy_ShouldSkipSecondInvocation()
    {
        var cartService = new FakeCartService(FakeCartService.BuildSingleLineSnapshot());
        var finalizeStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFinalize = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var salesService = new FakeSalesService
        {
            NextResult = new CheckoutResult(
                saleId: "sale-5005",
                status: SaleStatus.Completed,
                currencyCode: "USD",
                subtotalMinor: 1000,
                taxMinor: 50,
                totalMinor: 1050,
                paidMinor: 1050,
                changeDueMinor: 0,
                completedAtUtc: DateTime.UtcNow,
                paymentIds: ["pay-5005"]),
            FinalizeHandler = async (request, cancellationToken) =>
            {
                _ = request;
                _ = cancellationToken;
                finalizeStarted.TrySetResult(true);
                await releaseFinalize.Task;
                return new CheckoutResult(
                    saleId: "sale-5005",
                    status: SaleStatus.Completed,
                    currencyCode: "USD",
                    subtotalMinor: 1000,
                    taxMinor: 50,
                    totalMinor: 1050,
                    paidMinor: 1050,
                    changeDueMinor: 0,
                    completedAtUtc: DateTime.UtcNow,
                    paymentIds: ["pay-5005"]);
            }
        };

        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var settingsService = new FakeSettingsService();
        var receiptPrinter = new FakeReceiptPrinter
        {
            IsAvailable = false
        };

        var viewModel = new CheckoutPageViewModel(
            cartService,
            salesService,
            authService,
            settingsService,
            receiptPrinter);

        Task<string?> firstCall = viewModel.CompleteCheckoutAsync();
        await finalizeStarted.Task;

        string? secondResult = await viewModel.CompleteCheckoutAsync();

        releaseFinalize.TrySetResult(true);
        string? firstResult = await firstCall;

        Assert.Equal("sale-5005", firstResult);
        Assert.Null(secondResult);
        Assert.Equal(1, salesService.FinalizeCallCount);
    }

    private sealed class FakeCartService : ICartService
    {
        private CartSnapshot _snapshot;

        public FakeCartService(CartSnapshot snapshot)
        {
            _snapshot = snapshot;
        }

        public Exception? GetSnapshotException { get; set; }

        public int ClearCallCount { get; private set; }

        public static CartSnapshot EmptySnapshot { get; } = new(
            Lines: Array.Empty<CartLineSnapshot>(),
            Subtotal: new Money(0, "USD"),
            TaxTotal: new Money(0, "USD"),
            GrandTotal: new Money(0, "USD"),
            ItemCount: 0);

        public static CartSnapshot BuildSingleLineSnapshot()
        {
            CartLineSnapshot line = new(
                LineId: "line-1",
                ProductId: "product-1",
                ProductVariantId: null,
                Quantity: 1,
                UnitPrice: new Money(1000, "USD"),
                LineSubtotal: new Money(1000, "USD"),
                LineTax: new Money(50, "USD"),
                LineTotal: new Money(1050, "USD"));

            return new CartSnapshot(
                Lines: [line],
                Subtotal: new Money(1000, "USD"),
                TaxTotal: new Money(50, "USD"),
                GrandTotal: new Money(1050, "USD"),
                ItemCount: 1);
        }

        public static CartSnapshot BuildVariantAndMultiItemSnapshot()
        {
            CartLineSnapshot line1 = new(
                LineId: "line-1",
                ProductId: "product-1",
                ProductVariantId: null,
                Quantity: 2,
                UnitPrice: new Money(1000, "USD"),
                LineSubtotal: new Money(2000, "USD"),
                LineTax: new Money(100, "USD"),
                LineTotal: new Money(2100, "USD"));

            CartLineSnapshot line2 = new(
                LineId: "line-2",
                ProductId: "product-2",
                ProductVariantId: "VAR-L",
                Quantity: 1,
                UnitPrice: new Money(500, "USD"),
                LineSubtotal: new Money(500, "USD"),
                LineTax: new Money(25, "USD"),
                LineTotal: new Money(525, "USD"));

            return new CartSnapshot(
                Lines: [line1, line2],
                Subtotal: new Money(2500, "USD"),
                TaxTotal: new Money(125, "USD"),
                GrandTotal: new Money(2625, "USD"),
                ItemCount: 3);
        }

        public Task<CartSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
        {
            if (GetSnapshotException is not null)
            {
                throw GetSnapshotException;
            }

            return Task.FromResult(_snapshot);
        }

        public Task<CartSnapshot> AddLineAsync(CartLineInput line, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("AddLineAsync is not required for this test.");
        }

        public Task<CartSnapshot> UpdateLineQuantityAsync(string lineId, int quantity, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("UpdateLineQuantityAsync is not required for this test.");
        }

        public Task<CartSnapshot> RemoveLineAsync(string lineId, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("RemoveLineAsync is not required for this test.");
        }

        public Task ClearAsync(CancellationToken cancellationToken = default)
        {
            ClearCallCount++;
            _snapshot = EmptySnapshot;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSalesService : ISalesService
    {
        public CheckoutRequest? LastCheckoutRequest { get; private set; }

        public int FinalizeCallCount { get; private set; }

        public Func<CheckoutRequest, CancellationToken, Task<CheckoutResult>>? FinalizeHandler { get; set; }

        public CheckoutResult NextResult { get; set; } = new(
            saleId: "sale-default",
            status: SaleStatus.Completed,
            currencyCode: "USD",
            subtotalMinor: 1000,
            taxMinor: 50,
            totalMinor: 1050,
            paidMinor: 1050,
            changeDueMinor: 0,
            completedAtUtc: DateTime.UtcNow,
            paymentIds: ["pay-default"]);

        public Task<Sale> CreateDraftAsync(
            string branchId,
            string registerId,
            string cashierUserId,
            string currencyCode,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("CreateDraftAsync is not required for this test.");
        }

        public Task<CheckoutResult> FinalizeAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
        {
            FinalizeCallCount++;
            LastCheckoutRequest = request;

            if (FinalizeHandler is not null)
            {
                return FinalizeHandler(request, cancellationToken);
            }

            return Task.FromResult(NextResult);
        }

        public Task<Sale?> GetByIdAsync(string saleId, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("GetByIdAsync is not required for this test.");
        }

        public Task VoidAsync(
            string saleId,
            string managerApprovalUserId,
            DateTime currentUtc,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("VoidAsync is not required for this test.");
        }

        public Task MarkRefundedAsync(
            string saleId,
            bool isFullyRefunded,
            string managerApprovalUserId,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("MarkRefundedAsync is not required for this test.");
        }
    }

    private sealed class FakeAuthService : IAuthService
    {
        private readonly AuthSession? _session;

        public FakeAuthService(AuthSession? session)
        {
            _session = session;
        }

        public Task<AuthResult> SignInAsync(string username, string pinOrPassword, CancellationToken cancellationToken = default)
        {
            return _session is null
                ? Task.FromResult(AuthResult.Fail("No fake session configured."))
                : Task.FromResult(AuthResult.Success(_session));
        }

        public Task SignOutAsync(CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<AuthSession?> GetCurrentSessionAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_session);
        }

        public bool IsAuthorizedFor(RoleType requiredRole, RoleType actualRole)
        {
            return actualRole >= requiredRole;
        }
    }

    private sealed class FakeSettingsService : ISettingsService
    {
        public string AssignedBranchId { get; set; } = "branch-default";

        public string AssignedRegisterId { get; set; } = "register-default";

        public TaxRule? DefaultTaxRule { get; set; } = new("VAT", 500, false);

        public Exception? GetDefaultTaxRuleException { get; set; }

        public Exception? GetAssignedBranchIdException { get; set; }

        public Exception? GetAssignedRegisterIdException { get; set; }

        public Exception? GetReceiptHeaderException { get; set; }

        public string? ReceiptHeader { get; set; } = "OFFLINE POS RECEIPT";

        public string? ReceiptFooter { get; set; } = "Thank you.";

        public Task<AppSetting?> GetAsync(string scope, string? scopeId, string key, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<AppSetting?>(null);
        }

        public Task SetAsync(AppSetting setting, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("SetAsync is not required for this test.");
        }

        public Task<string> GetCurrencyCodeAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult("USD");
        }

        public Task<TaxRule?> GetDefaultTaxRuleAsync(CancellationToken cancellationToken = default)
        {
            if (GetDefaultTaxRuleException is not null)
            {
                throw GetDefaultTaxRuleException;
            }

            return Task.FromResult(DefaultTaxRule);
        }

        public Task<string?> GetReceiptHeaderAsync(CancellationToken cancellationToken = default)
        {
            if (GetReceiptHeaderException is not null)
            {
                throw GetReceiptHeaderException;
            }

            return Task.FromResult(ReceiptHeader);
        }

        public Task<string?> GetReceiptFooterAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(ReceiptFooter);
        }

        public Task<string> GetAssignedBranchIdAsync(CancellationToken cancellationToken = default)
        {
            if (GetAssignedBranchIdException is not null)
            {
                throw GetAssignedBranchIdException;
            }

            return Task.FromResult(AssignedBranchId);
        }

        public Task<string> GetAssignedRegisterIdAsync(CancellationToken cancellationToken = default)
        {
            if (GetAssignedRegisterIdException is not null)
            {
                throw GetAssignedRegisterIdException;
            }

            return Task.FromResult(AssignedRegisterId);
        }
    }

    private sealed class FakeReceiptPrinter : IReceiptPrinter
    {
        public bool IsAvailable { get; set; } = true;

        public ReceiptPrintResult NextPrintResult { get; set; } = ReceiptPrintResult.Success("job-default");

        public Exception? IsAvailableException { get; set; }

        public Exception? PrintException { get; set; }

        public int PrintCallCount { get; private set; }

        public string? LastDocumentId { get; private set; }

        public string? LastPrintableContent { get; private set; }

        public Task<ReceiptPrintResult> PrintAsync(
            string documentId,
            string printableContent,
            CancellationToken cancellationToken = default)
        {
            PrintCallCount++;
            LastDocumentId = documentId;
            LastPrintableContent = printableContent;

            if (PrintException is not null)
            {
                throw PrintException;
            }

            return Task.FromResult(NextPrintResult);
        }

        public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
        {
            if (IsAvailableException is not null)
            {
                throw IsAvailableException;
            }

            return Task.FromResult(IsAvailable);
        }
    }
}
