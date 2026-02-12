// -----------------------------------------------------------------------------
// File: ViewModels/PosPageViewModelTests.cs
// Purpose: Verifies PosPageViewModel scan/add and line-adjustment behaviors.
// Scope: Step 26 baseline viewmodel test coverage for POS workflows.
// -----------------------------------------------------------------------------

using POS.App.ViewModels;
using POS.Application.Abstractions;
using POS.Domain.Entities;
using POS.Domain.ValueObjects;
using Xunit;

namespace POS.App.Tests.ViewModels;

/// <summary>
/// Tests for <see cref="PosPageViewModel"/>.
/// </summary>
public sealed class PosPageViewModelTests
{
    /// <summary>
    /// Verifies initialize maps cart snapshot values into bindable line and totals fields.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenSnapshotExists_ShouldPopulateCartLinesAndTotals()
    {
        var initialSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-init",
                    ProductId: "product-9",
                    ProductVariantId: "variant-blue",
                    Quantity: 3,
                    UnitPrice: new Money(250, "USD"),
                    LineSubtotal: new Money(750, "USD"),
                    LineTax: new Money(38, "USD"),
                    LineTotal: new Money(788, "USD"))
            ],
            Subtotal: new Money(750, "USD"),
            TaxTotal: new Money(38, "USD"),
            GrandTotal: new Money(788, "USD"),
            ItemCount: 3);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(initialSnapshot);
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.InitializeAsync();

        Assert.Single(viewModel.CartLines);
        Assert.Equal("product-9", viewModel.CartLines[0].Title);
        Assert.Equal("Product: product-9 | Variant: variant-blue", viewModel.CartLines[0].Subtitle);
        Assert.Equal("Qty: 3", viewModel.CartLines[0].QuantityText);
        Assert.Equal("USD 7.50", viewModel.SubtotalText);
        Assert.Equal("USD 0.38", viewModel.TaxText);
        Assert.Equal("USD 7.88", viewModel.TotalText);
        Assert.Equal("3 items", viewModel.ItemCountText);
    }

    /// <summary>
    /// Verifies initialize propagates snapshot-load exceptions and preserves default state.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenGetSnapshotThrows_ShouldPropagateExceptionAndKeepDefaults()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            GetSnapshotException = new InvalidOperationException("cart snapshot unavailable")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        InvalidOperationException ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => viewModel.InitializeAsync());

        Assert.Equal("cart snapshot unavailable", ex.Message);
        Assert.Empty(viewModel.CartLines);
        Assert.Equal("USD 0.00", viewModel.SubtotalText);
        Assert.Equal("USD 0.00", viewModel.TaxText);
        Assert.Equal("USD 0.00", viewModel.TotalText);
        Assert.Equal("0 items", viewModel.ItemCountText);
        Assert.Equal("Ready to scan barcode or enter SKU.", viewModel.StatusMessage);
        Assert.False(viewModel.HasStatusError);
    }

    /// <summary>
    /// Verifies initialize propagates cancellation and preserves default state.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenGetSnapshotIsCanceled_ShouldPropagateCancellationAndKeepDefaults()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            GetSnapshotException = new OperationCanceledException("snapshot canceled")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        OperationCanceledException ex = await Assert.ThrowsAsync<OperationCanceledException>(
            () => viewModel.InitializeAsync());

        Assert.Equal("snapshot canceled", ex.Message);
        Assert.Empty(viewModel.CartLines);
        Assert.Equal("USD 0.00", viewModel.SubtotalText);
        Assert.Equal("USD 0.00", viewModel.TaxText);
        Assert.Equal("USD 0.00", viewModel.TotalText);
        Assert.Equal("0 items", viewModel.ItemCountText);
        Assert.Equal("Ready to scan barcode or enter SKU.", viewModel.StatusMessage);
        Assert.False(viewModel.HasStatusError);
    }

    /// <summary>
    /// Verifies add action fails fast when barcode/SKU input is missing.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenInputIsEmpty_ShouldSetErrorAndSkipLookup()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();

        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "   "
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Enter a barcode or SKU.", viewModel.StatusMessage);
        Assert.Equal(0, productService.FindByBarcodeCallCount);
        Assert.Equal(0, productService.FindBySkuCallCount);
        Assert.Equal(0, cartService.AddLineCallCount);
    }

    /// <summary>
    /// Verifies SKU fallback lookup adds line with tax defaults and updates cart text fields.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenSkuLookupSucceeds_ShouldAddLineAndUpdateSnapshot()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Soda",
            categoryId: "category-1",
            basePrice: new Money(250, "USD"),
            taxCode: null);

        var variant = new ProductVariant(
            id: "variant-1",
            productId: "product-1",
            sku: "SODA-L",
            attribute1Name: "Size",
            attribute1Value: "Large",
            attribute2Name: null,
            attribute2Value: null);

        var lookup = new ProductLookupResult(
            Product: product,
            Variant: variant,
            EffectiveUnitPrice: new Money(250, "USD"),
            MatchedBarcode: null);

        var productService = new FakeProductService
        {
            NextBarcodeLookup = null,
            NextSkuLookup = lookup
        };

        var updatedSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-1",
                    ProductId: "product-1",
                    ProductVariantId: "variant-1",
                    Quantity: 1,
                    UnitPrice: new Money(250, "USD"),
                    LineSubtotal: new Money(250, "USD"),
                    LineTax: new Money(13, "USD"),
                    LineTotal: new Money(263, "USD"))
            ],
            Subtotal: new Money(250, "USD"),
            TaxTotal: new Money(13, "USD"),
            GrandTotal: new Money(263, "USD"),
            ItemCount: 1);

        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            NextAddLineSnapshot = updatedSnapshot
        };

        var settingsService = new FakeSettingsService
        {
            DefaultTaxRule = new TaxRule("VAT", 500, false)
        };

        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "SKU-1"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.True(added);
        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Added: Soda", viewModel.StatusMessage);
        Assert.Equal(string.Empty, viewModel.ScanOrSkuInput);

        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(1, productService.FindBySkuCallCount);
        Assert.Equal(1, cartService.AddLineCallCount);
        Assert.NotNull(cartService.LastAddedLine);
        Assert.Equal("VAT", cartService.LastAddedLine!.TaxCode);
        Assert.Equal(500, cartService.LastAddedLine.TaxRateBasisPoints);
        Assert.Equal("product-1", cartService.LastAddedLine.ProductId);
        Assert.Equal("variant-1", cartService.LastAddedLine.ProductVariantId);

        Assert.Single(viewModel.CartLines);
        Assert.Equal("Soda (SODA-L)", viewModel.CartLines[0].Title);
        Assert.Equal("Qty: 1", viewModel.CartLines[0].QuantityText);
        Assert.Equal("USD 2.50", viewModel.SubtotalText);
        Assert.Equal("USD 0.13", viewModel.TaxText);
        Assert.Equal("USD 2.63", viewModel.TotalText);
        Assert.Equal("1 item", viewModel.ItemCountText);
    }

    /// <summary>
    /// Verifies add flow succeeds when cart merges into an existing line and no new line ID is introduced.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenLineIdIsUnchanged_ShouldUseProductIdFallbackTitle()
    {
        var product = new Product(
            id: "product-merge",
            sku: "SKU-MERGE",
            name: "Merged Product Name",
            categoryId: "category-1",
            basePrice: new Money(250, "USD"),
            taxCode: null);

        var lookup = new ProductLookupResult(
            Product: product,
            Variant: null,
            EffectiveUnitPrice: new Money(250, "USD"),
            MatchedBarcode: "555555");

        var initialSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-merge",
                    ProductId: "product-merge",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(250, "USD"),
                    LineSubtotal: new Money(250, "USD"),
                    LineTax: new Money(13, "USD"),
                    LineTotal: new Money(263, "USD"))
            ],
            Subtotal: new Money(250, "USD"),
            TaxTotal: new Money(13, "USD"),
            GrandTotal: new Money(263, "USD"),
            ItemCount: 1);

        // Existing line is updated in-place; no new line ID appears.
        var mergedSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-merge",
                    ProductId: "product-merge",
                    ProductVariantId: null,
                    Quantity: 2,
                    UnitPrice: new Money(250, "USD"),
                    LineSubtotal: new Money(500, "USD"),
                    LineTax: new Money(25, "USD"),
                    LineTotal: new Money(525, "USD"))
            ],
            Subtotal: new Money(500, "USD"),
            TaxTotal: new Money(25, "USD"),
            GrandTotal: new Money(525, "USD"),
            ItemCount: 2);

        var productService = new FakeProductService
        {
            NextBarcodeLookup = lookup
        };
        var cartService = new FakeCartService(initialSnapshot)
        {
            NextAddLineSnapshot = mergedSnapshot
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "555555"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.True(added);
        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Added: Merged Product Name", viewModel.StatusMessage);
        Assert.Single(viewModel.CartLines);
        Assert.Equal("product-merge", viewModel.CartLines[0].Title);
        Assert.Equal("Qty: 2", viewModel.CartLines[0].QuantityText);
        Assert.Equal("2 items", viewModel.ItemCountText);
    }

    /// <summary>
    /// Verifies add action falls back to VAT/0/non-inclusive when default tax settings are missing.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenDefaultTaxRuleIsMissing_ShouldUseVatZeroDefaults()
    {
        var product = new Product(
            id: "product-2",
            sku: "SKU-2",
            name: "Water",
            categoryId: "category-1",
            basePrice: new Money(100, "USD"),
            taxCode: null);

        var lookup = new ProductLookupResult(
            Product: product,
            Variant: null,
            EffectiveUnitPrice: new Money(100, "USD"),
            MatchedBarcode: "222222");

        var productService = new FakeProductService
        {
            NextBarcodeLookup = lookup
        };

        var updatedSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-2",
                    ProductId: "product-2",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(100, "USD"),
                    LineSubtotal: new Money(100, "USD"),
                    LineTax: new Money(0, "USD"),
                    LineTotal: new Money(100, "USD"))
            ],
            Subtotal: new Money(100, "USD"),
            TaxTotal: new Money(0, "USD"),
            GrandTotal: new Money(100, "USD"),
            ItemCount: 1);

        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            NextAddLineSnapshot = updatedSnapshot
        };

        var settingsService = new FakeSettingsService
        {
            DefaultTaxRule = null
        };

        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "222222"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.True(added);
        Assert.NotNull(cartService.LastAddedLine);
        Assert.Equal("VAT", cartService.LastAddedLine!.TaxCode);
        Assert.Equal(0, cartService.LastAddedLine.TaxRateBasisPoints);
        Assert.False(cartService.LastAddedLine.IsTaxInclusive);
    }

    /// <summary>
    /// Verifies product-level tax code takes precedence over default settings tax code.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenProductTaxCodePresent_ShouldUseProductTaxCode()
    {
        var product = new Product(
            id: "product-tax",
            sku: "SKU-TAX",
            name: "Juice",
            categoryId: "category-1",
            basePrice: new Money(300, "USD"),
            taxCode: "GST");

        var lookup = new ProductLookupResult(
            Product: product,
            Variant: null,
            EffectiveUnitPrice: new Money(300, "USD"),
            MatchedBarcode: "333333");

        var productService = new FakeProductService
        {
            NextBarcodeLookup = lookup
        };

        var updatedSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-tax",
                    ProductId: "product-tax",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(300, "USD"),
                    LineSubtotal: new Money(300, "USD"),
                    LineTax: new Money(15, "USD"),
                    LineTotal: new Money(315, "USD"))
            ],
            Subtotal: new Money(300, "USD"),
            TaxTotal: new Money(15, "USD"),
            GrandTotal: new Money(315, "USD"),
            ItemCount: 1);

        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            NextAddLineSnapshot = updatedSnapshot
        };

        var settingsService = new FakeSettingsService
        {
            DefaultTaxRule = new TaxRule("VAT", 500, false)
        };

        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "333333"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.True(added);
        Assert.NotNull(cartService.LastAddedLine);
        Assert.Equal("GST", cartService.LastAddedLine!.TaxCode);
    }

    /// <summary>
    /// Verifies barcode-match path does not invoke SKU fallback lookup.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenBarcodeLookupSucceeds_ShouldSkipSkuLookup()
    {
        var product = new Product(
            id: "product-barcode",
            sku: "SKU-BC",
            name: "Chips",
            categoryId: "category-1",
            basePrice: new Money(150, "USD"));

        var lookup = new ProductLookupResult(
            Product: product,
            Variant: null,
            EffectiveUnitPrice: new Money(150, "USD"),
            MatchedBarcode: "444444");

        var productService = new FakeProductService
        {
            NextBarcodeLookup = lookup,
            NextSkuLookup = null
        };

        var updatedSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-barcode",
                    ProductId: "product-barcode",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(150, "USD"),
                    LineSubtotal: new Money(150, "USD"),
                    LineTax: new Money(8, "USD"),
                    LineTotal: new Money(158, "USD"))
            ],
            Subtotal: new Money(150, "USD"),
            TaxTotal: new Money(8, "USD"),
            GrandTotal: new Money(158, "USD"),
            ItemCount: 1);

        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            NextAddLineSnapshot = updatedSnapshot
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "444444"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.True(added);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(0, productService.FindBySkuCallCount);
        Assert.Equal(1, cartService.AddLineCallCount);
        Assert.False(viewModel.HasStatusError);
    }

    /// <summary>
    /// Verifies add-line exceptions are surfaced as status errors.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenAddLineThrows_ShouldSetError()
    {
        var product = new Product(
            id: "product-add-err",
            sku: "SKU-ADD-ERR",
            name: "Soap",
            categoryId: "category-1",
            basePrice: new Money(200, "USD"));

        var lookup = new ProductLookupResult(
            Product: product,
            Variant: null,
            EffectiveUnitPrice: new Money(200, "USD"),
            MatchedBarcode: "555555");

        var productService = new FakeProductService
        {
            NextBarcodeLookup = lookup
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            AddLineException = new InvalidOperationException("add failed")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "555555"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("add failed", viewModel.StatusMessage);
        Assert.Equal(1, cartService.AddLineCallCount);
    }

    /// <summary>
    /// Verifies add-line exceptions with empty messages use generic fallback status text.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenAddLineThrowsEmptyMessage_ShouldSetGenericError()
    {
        var product = new Product(
            id: "product-add-empty",
            sku: "SKU-ADD-EMPTY",
            name: "Toothpaste",
            categoryId: "category-1",
            basePrice: new Money(300, "USD"));

        var lookup = new ProductLookupResult(
            Product: product,
            Variant: null,
            EffectiveUnitPrice: new Money(300, "USD"),
            MatchedBarcode: "666666");

        var productService = new FakeProductService
        {
            NextBarcodeLookup = lookup
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            AddLineException = new InvalidOperationException("   ")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "666666"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("An unexpected error occurred.", viewModel.StatusMessage);
        Assert.Equal(1, cartService.AddLineCallCount);
    }

    /// <summary>
    /// Verifies tax-settings lookup exceptions are surfaced and add-line is not attempted.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenDefaultTaxLookupThrows_ShouldSetErrorAndSkipAddLine()
    {
        var product = new Product(
            id: "product-tax-error",
            sku: "SKU-TAX-ERR",
            name: "Butter",
            categoryId: "category-1",
            basePrice: new Money(450, "USD"));

        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(
                Product: product,
                Variant: null,
                EffectiveUnitPrice: new Money(450, "USD"),
                MatchedBarcode: "777777")
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService
        {
            GetDefaultTaxRuleException = new InvalidOperationException("tax lookup failed")
        };
        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "777777"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("tax lookup failed", viewModel.StatusMessage);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(0, productService.FindBySkuCallCount);
        Assert.Equal(0, cartService.AddLineCallCount);
    }

    /// <summary>
    /// Verifies tax-settings lookup exceptions with empty messages use generic fallback text.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenDefaultTaxLookupThrowsEmptyMessage_ShouldSetGenericError()
    {
        var product = new Product(
            id: "product-tax-empty",
            sku: "SKU-TAX-EMPTY",
            name: "Cheese",
            categoryId: "category-1",
            basePrice: new Money(550, "USD"));

        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(
                Product: product,
                Variant: null,
                EffectiveUnitPrice: new Money(550, "USD"),
                MatchedBarcode: "888888")
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService
        {
            GetDefaultTaxRuleException = new InvalidOperationException("   ")
        };
        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "888888"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("An unexpected error occurred.", viewModel.StatusMessage);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(0, productService.FindBySkuCallCount);
        Assert.Equal(0, cartService.AddLineCallCount);
    }

    /// <summary>
    /// Verifies lookup exceptions with specific messages are surfaced directly.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenLookupThrows_ShouldSetSpecificError()
    {
        var productService = new FakeProductService
        {
            FindByBarcodeException = new InvalidOperationException("lookup failed")
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();

        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "SKU-ERR"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("lookup failed", viewModel.StatusMessage);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(0, productService.FindBySkuCallCount);
        Assert.Equal(0, cartService.AddLineCallCount);
    }

    /// <summary>
    /// Verifies SKU lookup exceptions are surfaced when barcode lookup misses first.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenSkuLookupThrows_ShouldSetSpecificError()
    {
        var productService = new FakeProductService
        {
            NextBarcodeLookup = null,
            FindBySkuException = new InvalidOperationException("sku lookup failed")
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();

        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "SKU-ERR"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("sku lookup failed", viewModel.StatusMessage);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(1, productService.FindBySkuCallCount);
        Assert.Equal(0, cartService.AddLineCallCount);
    }

    /// <summary>
    /// Verifies SKU lookup exceptions with blank messages use generic fallback status text.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenSkuLookupThrowsBlankMessage_ShouldSetGenericError()
    {
        var productService = new FakeProductService
        {
            NextBarcodeLookup = null,
            FindBySkuException = new InvalidOperationException(" ")
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();

        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "SKU-ERR-BLANK"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("An unexpected error occurred.", viewModel.StatusMessage);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(1, productService.FindBySkuCallCount);
        Assert.Equal(0, cartService.AddLineCallCount);
    }

    /// <summary>
    /// Verifies lookup exceptions with empty messages fall back to generic status error text.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenLookupThrowsEmptyMessage_ShouldSetGenericError()
    {
        var productService = new FakeProductService
        {
            FindByBarcodeException = new InvalidOperationException(string.Empty)
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();

        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "SKU-ERR"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("An unexpected error occurred.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies add action reports lookup-not-found when both barcode and SKU lookups miss.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenNoProductFound_ShouldSetErrorAndSkipAddLine()
    {
        var productService = new FakeProductService
        {
            NextBarcodeLookup = null,
            NextSkuLookup = null
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();

        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "UNKNOWN"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("No product found for the entered barcode/SKU.", viewModel.StatusMessage);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(1, productService.FindBySkuCallCount);
        Assert.Equal(0, cartService.AddLineCallCount);
    }

    /// <summary>
    /// Verifies pre-add snapshot read failures are surfaced and skip line-add writes.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenPreAddSnapshotReadThrows_ShouldSetSpecificErrorAndSkipAddLine()
    {
        var product = new Product(
            id: "product-preadd-1",
            sku: "SKU-PREADD-1",
            name: "Crackers",
            categoryId: "category-1",
            basePrice: new Money(250, "USD"));

        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(
                Product: product,
                Variant: null,
                EffectiveUnitPrice: new Money(250, "USD"),
                MatchedBarcode: "991122")
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            GetSnapshotException = new InvalidOperationException("snapshot read failed")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "991122"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("snapshot read failed", viewModel.StatusMessage);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(0, productService.FindBySkuCallCount);
        Assert.Equal(0, cartService.AddLineCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies pre-add snapshot read failures with blank messages use generic fallback text.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenPreAddSnapshotReadThrowsBlankMessage_ShouldSetGenericError()
    {
        var product = new Product(
            id: "product-preadd-2",
            sku: "SKU-PREADD-2",
            name: "Cereal",
            categoryId: "category-1",
            basePrice: new Money(450, "USD"));

        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(
                Product: product,
                Variant: null,
                EffectiveUnitPrice: new Money(450, "USD"),
                MatchedBarcode: "991133")
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            GetSnapshotException = new InvalidOperationException(" ")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "991133"
        };

        bool added = await viewModel.AddFromScanOrSkuAsync();

        Assert.False(added);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("An unexpected error occurred.", viewModel.StatusMessage);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(0, productService.FindBySkuCallCount);
        Assert.Equal(0, cartService.AddLineCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies a second add request is ignored while the first add is in progress.
    /// </summary>
    [Fact]
    public async Task AddFromScanOrSkuAsync_WhenAlreadyBusy_ShouldReturnFalseWithoutSecondLookup()
    {
        var firstLookupStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstLookup = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var productService = new FakeProductService
        {
            FindByBarcodeHandler = async (barcode, cancellationToken) =>
            {
                _ = barcode;
                _ = cancellationToken;
                firstLookupStarted.TrySetResult(true);
                await releaseFirstLookup.Task;
                return null;
            }
        };
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService)
        {
            ScanOrSkuInput = "SKU-1"
        };

        Task<bool> firstCall = viewModel.AddFromScanOrSkuAsync();
        await firstLookupStarted.Task;

        bool secondCall = await viewModel.AddFromScanOrSkuAsync();

        releaseFirstLookup.TrySetResult(true);
        bool firstResult = await firstCall;

        Assert.False(secondCall);
        Assert.False(firstResult);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(1, productService.FindBySkuCallCount);
    }

    /// <summary>
    /// Verifies quantity increment updates the cart line and surface totals/status.
    /// </summary>
    [Fact]
    public async Task IncreaseLineQuantityAsync_WhenLineExists_ShouldUpdateLineQuantity()
    {
        var startingSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-1",
                    ProductId: "product-1",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(1000, "USD"),
                    LineSubtotal: new Money(1000, "USD"),
                    LineTax: new Money(50, "USD"),
                    LineTotal: new Money(1050, "USD"))
            ],
            Subtotal: new Money(1000, "USD"),
            TaxTotal: new Money(50, "USD"),
            GrandTotal: new Money(1050, "USD"),
            ItemCount: 1);

        var updatedSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-1",
                    ProductId: "product-1",
                    ProductVariantId: null,
                    Quantity: 2,
                    UnitPrice: new Money(1000, "USD"),
                    LineSubtotal: new Money(2000, "USD"),
                    LineTax: new Money(100, "USD"),
                    LineTotal: new Money(2100, "USD"))
            ],
            Subtotal: new Money(2000, "USD"),
            TaxTotal: new Money(100, "USD"),
            GrandTotal: new Money(2100, "USD"),
            ItemCount: 2);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(startingSnapshot)
        {
            NextUpdateLineSnapshot = updatedSnapshot
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.IncreaseLineQuantityAsync("line-1");

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Quantity updated: 2", viewModel.StatusMessage);
        Assert.Equal(1, cartService.UpdateLineQuantityCallCount);
        Assert.Equal("line-1", cartService.LastUpdatedLineId);
        Assert.Equal(2, cartService.LastUpdatedLineQuantity);
        Assert.Single(viewModel.CartLines);
        Assert.Equal("Qty: 2", viewModel.CartLines[0].QuantityText);
        Assert.Equal("2 items", viewModel.ItemCountText);
        Assert.Equal("USD 21.00", viewModel.TotalText);
    }

    /// <summary>
    /// Verifies quantity decrement removes a line when quantity drops to zero.
    /// </summary>
    [Fact]
    public async Task DecreaseLineQuantityAsync_WhenQuantityReachesZero_ShouldRemoveLine()
    {
        var startingSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-1",
                    ProductId: "product-1",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(500, "USD"),
                    LineSubtotal: new Money(500, "USD"),
                    LineTax: new Money(25, "USD"),
                    LineTotal: new Money(525, "USD"))
            ],
            Subtotal: new Money(500, "USD"),
            TaxTotal: new Money(25, "USD"),
            GrandTotal: new Money(525, "USD"),
            ItemCount: 1);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(startingSnapshot)
        {
            NextRemoveLineSnapshot = FakeCartService.EmptySnapshot
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.DecreaseLineQuantityAsync("line-1");

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Line removed.", viewModel.StatusMessage);
        Assert.Equal(1, cartService.RemoveLineCallCount);
        Assert.Equal("line-1", cartService.LastRemovedLineId);
        Assert.Equal(0, cartService.UpdateLineQuantityCallCount);
        Assert.Empty(viewModel.CartLines);
        Assert.Equal("USD 0.00", viewModel.TotalText);
        Assert.Equal("0 items", viewModel.ItemCountText);
    }

    /// <summary>
    /// Verifies quantity decrement updates line when quantity remains above zero.
    /// </summary>
    [Fact]
    public async Task DecreaseLineQuantityAsync_WhenQuantityRemainsPositive_ShouldUpdateLineQuantity()
    {
        var startingSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-2",
                    ProductId: "product-2",
                    ProductVariantId: null,
                    Quantity: 2,
                    UnitPrice: new Money(500, "USD"),
                    LineSubtotal: new Money(1000, "USD"),
                    LineTax: new Money(50, "USD"),
                    LineTotal: new Money(1050, "USD"))
            ],
            Subtotal: new Money(1000, "USD"),
            TaxTotal: new Money(50, "USD"),
            GrandTotal: new Money(1050, "USD"),
            ItemCount: 2);

        var updatedSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-2",
                    ProductId: "product-2",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(500, "USD"),
                    LineSubtotal: new Money(500, "USD"),
                    LineTax: new Money(25, "USD"),
                    LineTotal: new Money(525, "USD"))
            ],
            Subtotal: new Money(500, "USD"),
            TaxTotal: new Money(25, "USD"),
            GrandTotal: new Money(525, "USD"),
            ItemCount: 1);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(startingSnapshot)
        {
            NextUpdateLineSnapshot = updatedSnapshot
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.DecreaseLineQuantityAsync("line-2");

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Quantity updated: 1", viewModel.StatusMessage);
        Assert.Equal(1, cartService.UpdateLineQuantityCallCount);
        Assert.Equal("line-2", cartService.LastUpdatedLineId);
        Assert.Equal(1, cartService.LastUpdatedLineQuantity);
        Assert.Equal(0, cartService.RemoveLineCallCount);
        Assert.Single(viewModel.CartLines);
        Assert.Equal("Qty: 1", viewModel.CartLines[0].QuantityText);
    }

    /// <summary>
    /// Verifies quantity changes report an error when the target line is missing.
    /// </summary>
    [Fact]
    public async Task IncreaseLineQuantityAsync_WhenLineIsMissing_ShouldSetErrorAndSkipMutations()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.IncreaseLineQuantityAsync("line-missing");

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Cart line was not found.", viewModel.StatusMessage);
        Assert.Equal(0, cartService.UpdateLineQuantityCallCount);
        Assert.Equal(0, cartService.RemoveLineCallCount);
    }

    /// <summary>
    /// Verifies quantity decrement also reports an error when the target line is missing.
    /// </summary>
    [Fact]
    public async Task DecreaseLineQuantityAsync_WhenLineIsMissing_ShouldSetErrorAndSkipMutations()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.DecreaseLineQuantityAsync("line-missing");

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Cart line was not found.", viewModel.StatusMessage);
        Assert.Equal(0, cartService.UpdateLineQuantityCallCount);
        Assert.Equal(0, cartService.RemoveLineCallCount);
    }

    /// <summary>
    /// Verifies snapshot-read exceptions in quantity increment path are surfaced directly.
    /// </summary>
    [Fact]
    public async Task IncreaseLineQuantityAsync_WhenSnapshotReadThrows_ShouldSetSpecificError()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            GetSnapshotException = new InvalidOperationException("snapshot unavailable")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.IncreaseLineQuantityAsync("line-1");

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("snapshot unavailable", viewModel.StatusMessage);
        Assert.Equal(0, cartService.UpdateLineQuantityCallCount);
        Assert.Equal(0, cartService.RemoveLineCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies snapshot-read exceptions with blank messages in decrement path use generic fallback text.
    /// </summary>
    [Fact]
    public async Task DecreaseLineQuantityAsync_WhenSnapshotReadThrowsBlankMessage_ShouldSetGenericError()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            GetSnapshotException = new InvalidOperationException(" ")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.DecreaseLineQuantityAsync("line-1");

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("An unexpected error occurred.", viewModel.StatusMessage);
        Assert.Equal(0, cartService.UpdateLineQuantityCallCount);
        Assert.Equal(0, cartService.RemoveLineCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies remove-line success updates cart snapshot and status.
    /// </summary>
    [Fact]
    public async Task RemoveLineAsync_WhenLineExists_ShouldRemoveAndUpdateSnapshot()
    {
        var startingSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-rm",
                    ProductId: "product-rm",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(500, "USD"),
                    LineSubtotal: new Money(500, "USD"),
                    LineTax: new Money(25, "USD"),
                    LineTotal: new Money(525, "USD"))
            ],
            Subtotal: new Money(500, "USD"),
            TaxTotal: new Money(25, "USD"),
            GrandTotal: new Money(525, "USD"),
            ItemCount: 1);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(startingSnapshot)
        {
            NextRemoveLineSnapshot = FakeCartService.EmptySnapshot
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.RemoveLineAsync("line-rm");

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Line removed.", viewModel.StatusMessage);
        Assert.Equal(1, cartService.RemoveLineCallCount);
        Assert.Equal("line-rm", cartService.LastRemovedLineId);
        Assert.Empty(viewModel.CartLines);
        Assert.Equal("USD 0.00", viewModel.TotalText);
        Assert.Equal("0 items", viewModel.ItemCountText);
    }

    /// <summary>
    /// Verifies remove operation surfaces service exception messages directly.
    /// </summary>
    [Fact]
    public async Task RemoveLineAsync_WhenCartServiceThrows_ShouldSetSpecificError()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            RemoveLineException = new InvalidOperationException("remove failed")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.RemoveLineAsync("line-1");

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("remove failed", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies remove-line guard throws when line identifier is missing.
    /// </summary>
    [Fact]
    public async Task RemoveLineAsync_WhenLineIdMissing_ShouldThrowArgumentException()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => viewModel.RemoveLineAsync("   "));

        Assert.Equal("lineId", exception.ParamName);
        Assert.Equal(0, cartService.RemoveLineCallCount);
    }

    /// <summary>
    /// Verifies remove operation surfaces generic error when cart service throws empty-message exception.
    /// </summary>
    [Fact]
    public async Task RemoveLineAsync_WhenCartServiceThrowsEmptyMessage_ShouldSetGenericError()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot)
        {
            RemoveLineException = new InvalidOperationException(string.Empty)
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.RemoveLineAsync("line-1");

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("An unexpected error occurred.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies remove-line ignores a second call while first remove operation is in progress.
    /// </summary>
    [Fact]
    public async Task RemoveLineAsync_WhenAlreadyBusy_ShouldSkipSecondRemove()
    {
        var firstRemoveStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirstRemove = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var startingSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-1",
                    ProductId: "product-1",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(500, "USD"),
                    LineSubtotal: new Money(500, "USD"),
                    LineTax: new Money(25, "USD"),
                    LineTotal: new Money(525, "USD"))
            ],
            Subtotal: new Money(500, "USD"),
            TaxTotal: new Money(25, "USD"),
            GrandTotal: new Money(525, "USD"),
            ItemCount: 1);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(startingSnapshot)
        {
            RemoveLineHandler = async (lineId, cancellationToken) =>
            {
                _ = lineId;
                _ = cancellationToken;
                firstRemoveStarted.TrySetResult(true);
                await releaseFirstRemove.Task;
                return FakeCartService.EmptySnapshot;
            }
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        Task firstRemove = viewModel.RemoveLineAsync("line-1");
        await firstRemoveStarted.Task;

        await viewModel.RemoveLineAsync("line-1");

        releaseFirstRemove.TrySetResult(true);
        await firstRemove;

        Assert.Equal(1, cartService.RemoveLineCallCount);
    }

    /// <summary>
    /// Verifies quantity update ignores a second request while the first update is still in progress.
    /// </summary>
    [Fact]
    public async Task IncreaseLineQuantityAsync_WhenAlreadyBusy_ShouldSkipSecondUpdate()
    {
        var updateStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseUpdate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var startingSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-busy",
                    ProductId: "product-busy",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(700, "USD"),
                    LineSubtotal: new Money(700, "USD"),
                    LineTax: new Money(35, "USD"),
                    LineTotal: new Money(735, "USD"))
            ],
            Subtotal: new Money(700, "USD"),
            TaxTotal: new Money(35, "USD"),
            GrandTotal: new Money(735, "USD"),
            ItemCount: 1);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(startingSnapshot)
        {
            UpdateLineQuantityHandler = async (lineId, quantity, cancellationToken) =>
            {
                _ = lineId;
                _ = quantity;
                _ = cancellationToken;
                updateStarted.TrySetResult(true);
                await releaseUpdate.Task;
                return new CartSnapshot(
                    Lines:
                    [
                        new CartLineSnapshot(
                            LineId: "line-busy",
                            ProductId: "product-busy",
                            ProductVariantId: null,
                            Quantity: 2,
                            UnitPrice: new Money(700, "USD"),
                            LineSubtotal: new Money(1400, "USD"),
                            LineTax: new Money(70, "USD"),
                            LineTotal: new Money(1470, "USD"))
                    ],
                    Subtotal: new Money(1400, "USD"),
                    TaxTotal: new Money(70, "USD"),
                    GrandTotal: new Money(1470, "USD"),
                    ItemCount: 2);
            }
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        Task firstCall = viewModel.IncreaseLineQuantityAsync("line-busy");
        await updateStarted.Task;

        await viewModel.IncreaseLineQuantityAsync("line-busy");

        releaseUpdate.TrySetResult(true);
        await firstCall;

        Assert.Equal(1, cartService.UpdateLineQuantityCallCount);
    }

    /// <summary>
    /// Verifies quantity update guard throws when line identifier is missing.
    /// </summary>
    [Fact]
    public async Task IncreaseLineQuantityAsync_WhenLineIdMissing_ShouldThrowArgumentException()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => viewModel.IncreaseLineQuantityAsync("   "));

        Assert.Equal("lineId", exception.ParamName);
        Assert.Equal(0, cartService.UpdateLineQuantityCallCount);
        Assert.Equal(0, cartService.RemoveLineCallCount);
    }

    /// <summary>
    /// Verifies quantity decrement guard throws when line identifier is missing.
    /// </summary>
    [Fact]
    public async Task DecreaseLineQuantityAsync_WhenLineIdMissing_ShouldThrowArgumentException()
    {
        var productService = new FakeProductService();
        var cartService = new FakeCartService(FakeCartService.EmptySnapshot);
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        ArgumentException exception = await Assert.ThrowsAsync<ArgumentException>(
            () => viewModel.DecreaseLineQuantityAsync("   "));

        Assert.Equal("lineId", exception.ParamName);
        Assert.Equal(0, cartService.UpdateLineQuantityCallCount);
        Assert.Equal(0, cartService.RemoveLineCallCount);
    }

    /// <summary>
    /// Verifies update exceptions with empty messages fall back to generic status error text.
    /// </summary>
    [Fact]
    public async Task IncreaseLineQuantityAsync_WhenUpdateThrowsEmptyMessage_ShouldSetGenericError()
    {
        var startingSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-1",
                    ProductId: "product-1",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(1000, "USD"),
                    LineSubtotal: new Money(1000, "USD"),
                    LineTax: new Money(50, "USD"),
                    LineTotal: new Money(1050, "USD"))
            ],
            Subtotal: new Money(1000, "USD"),
            TaxTotal: new Money(50, "USD"),
            GrandTotal: new Money(1050, "USD"),
            ItemCount: 1);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(startingSnapshot)
        {
            UpdateLineQuantityException = new InvalidOperationException(string.Empty)
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.IncreaseLineQuantityAsync("line-1");

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("An unexpected error occurred.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies update exceptions with specific messages are surfaced directly.
    /// </summary>
    [Fact]
    public async Task IncreaseLineQuantityAsync_WhenUpdateThrows_ShouldSetSpecificError()
    {
        var startingSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-1",
                    ProductId: "product-1",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(1000, "USD"),
                    LineSubtotal: new Money(1000, "USD"),
                    LineTax: new Money(50, "USD"),
                    LineTotal: new Money(1050, "USD"))
            ],
            Subtotal: new Money(1000, "USD"),
            TaxTotal: new Money(50, "USD"),
            GrandTotal: new Money(1050, "USD"),
            ItemCount: 1);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(startingSnapshot)
        {
            UpdateLineQuantityException = new InvalidOperationException("update failed")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.IncreaseLineQuantityAsync("line-1");

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("update failed", viewModel.StatusMessage);
        Assert.Equal(1, cartService.UpdateLineQuantityCallCount);
        Assert.Equal(0, cartService.RemoveLineCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies decrement-remove exceptions with specific messages are surfaced directly.
    /// </summary>
    [Fact]
    public async Task DecreaseLineQuantityAsync_WhenRemoveThrows_ShouldSetSpecificError()
    {
        var startingSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-1",
                    ProductId: "product-1",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(500, "USD"),
                    LineSubtotal: new Money(500, "USD"),
                    LineTax: new Money(25, "USD"),
                    LineTotal: new Money(525, "USD"))
            ],
            Subtotal: new Money(500, "USD"),
            TaxTotal: new Money(25, "USD"),
            GrandTotal: new Money(525, "USD"),
            ItemCount: 1);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(startingSnapshot)
        {
            RemoveLineException = new InvalidOperationException("remove in decrement failed")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.DecreaseLineQuantityAsync("line-1");

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("remove in decrement failed", viewModel.StatusMessage);
        Assert.Equal(1, cartService.RemoveLineCallCount);
        Assert.Equal(0, cartService.UpdateLineQuantityCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies decrement-remove exceptions with blank messages use generic fallback status text.
    /// </summary>
    [Fact]
    public async Task DecreaseLineQuantityAsync_WhenRemoveThrowsBlankMessage_ShouldSetGenericError()
    {
        var startingSnapshot = new CartSnapshot(
            Lines:
            [
                new CartLineSnapshot(
                    LineId: "line-1",
                    ProductId: "product-1",
                    ProductVariantId: null,
                    Quantity: 1,
                    UnitPrice: new Money(500, "USD"),
                    LineSubtotal: new Money(500, "USD"),
                    LineTax: new Money(25, "USD"),
                    LineTotal: new Money(525, "USD"))
            ],
            Subtotal: new Money(500, "USD"),
            TaxTotal: new Money(25, "USD"),
            GrandTotal: new Money(525, "USD"),
            ItemCount: 1);

        var productService = new FakeProductService();
        var cartService = new FakeCartService(startingSnapshot)
        {
            RemoveLineException = new InvalidOperationException(" ")
        };
        var settingsService = new FakeSettingsService();
        var viewModel = new PosPageViewModel(productService, cartService, settingsService);

        await viewModel.DecreaseLineQuantityAsync("line-1");

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("An unexpected error occurred.", viewModel.StatusMessage);
        Assert.Equal(1, cartService.RemoveLineCallCount);
        Assert.Equal(0, cartService.UpdateLineQuantityCallCount);
        Assert.False(viewModel.IsBusy);
    }

    private sealed class FakeProductService : IProductService
    {
        public ProductLookupResult? NextBarcodeLookup { get; set; }

        public ProductLookupResult? NextSkuLookup { get; set; }

        public Exception? FindByBarcodeException { get; set; }

        public Exception? FindBySkuException { get; set; }

        public Func<string, CancellationToken, Task<ProductLookupResult?>>? FindByBarcodeHandler { get; set; }

        public int FindByBarcodeCallCount { get; private set; }

        public int FindBySkuCallCount { get; private set; }

        public Task<ProductLookupResult?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
        {
            FindByBarcodeCallCount++;

            if (FindByBarcodeException is not null)
            {
                throw FindByBarcodeException;
            }

            if (FindByBarcodeHandler is not null)
            {
                return FindByBarcodeHandler(barcode, cancellationToken);
            }

            return Task.FromResult(NextBarcodeLookup);
        }

        public Task<ProductLookupResult?> FindBySkuAsync(string sku, CancellationToken cancellationToken = default)
        {
            FindBySkuCallCount++;

            if (FindBySkuException is not null)
            {
                throw FindBySkuException;
            }

            return Task.FromResult(NextSkuLookup);
        }

        public Task<IReadOnlyList<ProductLookupResult>> SearchAsync(
            string query,
            int take = 25,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<ProductLookupResult>>(Array.Empty<ProductLookupResult>());
        }

        public Task<IReadOnlyList<ProductVariant>> GetVariantsAsync(string productId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<ProductVariant>>(Array.Empty<ProductVariant>());
        }
    }

    private sealed class FakeCartService : ICartService
    {
        private CartSnapshot _snapshot;

        public FakeCartService(CartSnapshot initialSnapshot)
        {
            _snapshot = initialSnapshot;
            NextAddLineSnapshot = initialSnapshot;
            NextUpdateLineSnapshot = initialSnapshot;
            NextRemoveLineSnapshot = initialSnapshot;
        }

        public static CartSnapshot EmptySnapshot { get; } = new(
            Lines: Array.Empty<CartLineSnapshot>(),
            Subtotal: new Money(0, "USD"),
            TaxTotal: new Money(0, "USD"),
            GrandTotal: new Money(0, "USD"),
            ItemCount: 0);

        public int AddLineCallCount { get; private set; }

        public int UpdateLineQuantityCallCount { get; private set; }

        public int RemoveLineCallCount { get; private set; }

        public CartLineInput? LastAddedLine { get; private set; }

        public string? LastUpdatedLineId { get; private set; }

        public int LastUpdatedLineQuantity { get; private set; }

        public string? LastRemovedLineId { get; private set; }

        public CartSnapshot NextAddLineSnapshot { get; set; }

        public CartSnapshot NextUpdateLineSnapshot { get; set; }

        public CartSnapshot NextRemoveLineSnapshot { get; set; }

        public Exception? AddLineException { get; set; }

        public Exception? RemoveLineException { get; set; }

        public Exception? UpdateLineQuantityException { get; set; }

        public Exception? GetSnapshotException { get; set; }

        public Func<string, int, CancellationToken, Task<CartSnapshot>>? UpdateLineQuantityHandler { get; set; }

        public Func<string, CancellationToken, Task<CartSnapshot>>? RemoveLineHandler { get; set; }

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
            AddLineCallCount++;
            LastAddedLine = line;

            if (AddLineException is not null)
            {
                throw AddLineException;
            }

            _snapshot = NextAddLineSnapshot;
            return Task.FromResult(_snapshot);
        }

        public Task<CartSnapshot> UpdateLineQuantityAsync(string lineId, int quantity, CancellationToken cancellationToken = default)
        {
            UpdateLineQuantityCallCount++;
            LastUpdatedLineId = lineId;
            LastUpdatedLineQuantity = quantity;

            if (UpdateLineQuantityException is not null)
            {
                throw UpdateLineQuantityException;
            }

            if (UpdateLineQuantityHandler is not null)
            {
                return UpdateLineQuantityHandler(lineId, quantity, cancellationToken);
            }

            _snapshot = NextUpdateLineSnapshot;
            return Task.FromResult(_snapshot);
        }

        public Task<CartSnapshot> RemoveLineAsync(string lineId, CancellationToken cancellationToken = default)
        {
            RemoveLineCallCount++;
            LastRemovedLineId = lineId;

            if (RemoveLineException is not null)
            {
                throw RemoveLineException;
            }

            if (RemoveLineHandler is not null)
            {
                return RemoveLineHandler(lineId, cancellationToken);
            }

            _snapshot = NextRemoveLineSnapshot;
            return Task.FromResult(_snapshot);
        }

        public Task ClearAsync(CancellationToken cancellationToken = default)
        {
            _snapshot = EmptySnapshot;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSettingsService : ISettingsService
    {
        public TaxRule? DefaultTaxRule { get; set; } = new("VAT", 0, false);

        public Exception? GetDefaultTaxRuleException { get; set; }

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
            return Task.FromResult<string?>("OFFLINE POS RECEIPT");
        }

        public Task<string?> GetReceiptFooterAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<string?>("Thank you.");
        }

        public Task<string> GetAssignedBranchIdAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult("branch-default");
        }

        public Task<string> GetAssignedRegisterIdAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult("register-default");
        }
    }
}
