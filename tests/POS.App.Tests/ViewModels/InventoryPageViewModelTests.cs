// -----------------------------------------------------------------------------
// File: ViewModels/InventoryPageViewModelTests.cs
// Purpose: Verifies InventoryPageViewModel lookup and adjustment behavior.
// Scope: Step 25 baseline viewmodel test coverage for inventory workflows.
// -----------------------------------------------------------------------------

using POS.App.ViewModels;
using POS.Application.Abstractions;
using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Domain.ValueObjects;
using Xunit;

namespace POS.App.Tests.ViewModels;

/// <summary>
/// Tests for <see cref="InventoryPageViewModel"/>.
/// </summary>
public sealed class InventoryPageViewModelTests
{
    /// <summary>
    /// Verifies initialize call sets instructional non-error status.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_ShouldSetInstructionStatus()
    {
        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService();
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService);

        await viewModel.InitializeAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Scan barcode or enter SKU to inspect stock.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies lookup validation fails when no barcode/SKU input is provided.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenInputIsEmpty_ShouldSetError()
    {
        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService();
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "   "
        };

        await viewModel.LookupProductAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Enter a barcode or SKU.", viewModel.StatusMessage);
        Assert.Equal(0, productService.FindByBarcodeCallCount);
        Assert.Equal(0, productService.FindBySkuCallCount);
    }

    /// <summary>
    /// Verifies successful lookup loads selected product, on-hand value, and filtered history.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenLookupSucceeds_ShouldPopulateStockAndHistory()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"),
            taxCode: "VAT");

        var productLookup = new ProductLookupResult(
            Product: product,
            Variant: null,
            EffectiveUnitPrice: new Money(1200, "USD"),
            MatchedBarcode: "111111");

        var inventoryService = new FakeInventoryService
        {
            OnHand = 14,
            Movements =
            [
                new InventoryMovement(
                    id: "mov-1",
                    branchId: "branch-1",
                    productId: "product-1",
                    productVariantId: null,
                    movementType: InventoryMovementType.StockIn,
                    quantityDelta: 20,
                    reasonCode: null,
                    sourceDocumentType: "stockin",
                    sourceDocumentId: "doc-1",
                    occurredAtUtc: DateTime.UtcNow.AddMinutes(-30)),
                new InventoryMovement(
                    id: "mov-2",
                    branchId: "branch-1",
                    productId: "product-1",
                    productVariantId: null,
                    movementType: InventoryMovementType.SaleOut,
                    quantityDelta: -6,
                    reasonCode: null,
                    sourceDocumentType: "sale",
                    sourceDocumentId: "sale-1",
                    occurredAtUtc: DateTime.UtcNow.AddMinutes(-20)),
                new InventoryMovement(
                    id: "mov-3",
                    branchId: "branch-1",
                    productId: "product-2",
                    productVariantId: null,
                    movementType: InventoryMovementType.StockIn,
                    quantityDelta: 10,
                    reasonCode: null,
                    sourceDocumentType: "stockin",
                    sourceDocumentId: "doc-2",
                    occurredAtUtc: DateTime.UtcNow.AddMinutes(-10))
            ]
        };

        var productService = new FakeProductService
        {
            NextBarcodeLookup = productLookup
        };

        var settingsService = new FakeSettingsService
        {
            AssignedBranchId = "branch-1"
        };
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Product loaded.", viewModel.StatusMessage);
        Assert.Equal("Milk", viewModel.SelectedProductName);
        Assert.Equal("On Hand: 14", viewModel.OnHandText);

        Assert.Equal(2, viewModel.RecentMovements.Count);
        Assert.Equal("StockIn", viewModel.RecentMovements[0].TypeText);
        Assert.Equal("+20", viewModel.RecentMovements[0].QuantityDeltaText);
        Assert.Equal("SaleOut", viewModel.RecentMovements[1].TypeText);
        Assert.Equal("-6", viewModel.RecentMovements[1].QuantityDeltaText);

        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(0, productService.FindBySkuCallCount);
        Assert.Equal(1, inventoryService.GetOnHandCallCount);
        Assert.Equal(1, inventoryService.GetMovementsCallCount);
    }

    /// <summary>
    /// Verifies variant lookup formats selected product title and filters movement history by variant.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenVariantIsMatched_ShouldFormatTitleAndFilterMovementsByVariant()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var variant = new ProductVariant(
            id: "variant-1",
            productId: "product-1",
            sku: "MILK-L",
            attribute1Name: "Size",
            attribute1Value: "Large",
            attribute2Name: null,
            attribute2Value: null);

        var productLookup = new ProductLookupResult(
            Product: product,
            Variant: variant,
            EffectiveUnitPrice: new Money(1200, "USD"),
            MatchedBarcode: "111112");

        var inventoryService = new FakeInventoryService
        {
            OnHand = 6,
            Movements =
            [
                new InventoryMovement(
                    id: "mov-v1",
                    branchId: "branch-1",
                    productId: "product-1",
                    productVariantId: "variant-1",
                    movementType: InventoryMovementType.StockIn,
                    quantityDelta: 8,
                    reasonCode: null,
                    sourceDocumentType: "stockin",
                    sourceDocumentId: "doc-v1",
                    occurredAtUtc: DateTime.UtcNow.AddMinutes(-20)),
                new InventoryMovement(
                    id: "mov-v2",
                    branchId: "branch-1",
                    productId: "product-1",
                    productVariantId: "variant-2",
                    movementType: InventoryMovementType.StockIn,
                    quantityDelta: 5,
                    reasonCode: null,
                    sourceDocumentType: "stockin",
                    sourceDocumentId: "doc-v2",
                    occurredAtUtc: DateTime.UtcNow.AddMinutes(-10))
            ]
        };

        var productService = new FakeProductService
        {
            NextBarcodeLookup = productLookup
        };

        var settingsService = new FakeSettingsService
        {
            AssignedBranchId = "branch-1"
        };
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111112"
        };

        await viewModel.LookupProductAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Milk (MILK-L)", viewModel.SelectedProductName);
        Assert.Equal("On Hand: 6", viewModel.OnHandText);
        Assert.Single(viewModel.RecentMovements);
        Assert.Equal("+8", viewModel.RecentMovements[0].QuantityDeltaText);
    }

    /// <summary>
    /// Verifies SKU lookup is used when barcode lookup misses and still loads product inventory details.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenBarcodeLookupMissesAndSkuMatches_ShouldPopulateStockAndHistory()
    {
        var product = new Product(
            id: "product-2",
            sku: "SKU-2",
            name: "Bread",
            categoryId: "category-1",
            basePrice: new Money(850, "USD"));

        var productLookup = new ProductLookupResult(
            Product: product,
            Variant: null,
            EffectiveUnitPrice: new Money(850, "USD"),
            MatchedBarcode: null);

        var inventoryService = new FakeInventoryService
        {
            OnHand = 11,
            Movements =
            [
                new InventoryMovement(
                    id: "mov-sku-1",
                    branchId: "branch-1",
                    productId: "product-2",
                    productVariantId: null,
                    movementType: InventoryMovementType.StockIn,
                    quantityDelta: 11,
                    reasonCode: null,
                    sourceDocumentType: "stockin",
                    sourceDocumentId: "doc-sku-1",
                    occurredAtUtc: DateTime.UtcNow.AddMinutes(-5))
            ]
        };

        var productService = new FakeProductService
        {
            NextBarcodeLookup = null,
            NextSkuLookup = productLookup
        };
        var settingsService = new FakeSettingsService { AssignedBranchId = "branch-1" };
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "SKU-2"
        };

        await viewModel.LookupProductAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Product loaded.", viewModel.StatusMessage);
        Assert.Equal("Bread", viewModel.SelectedProductName);
        Assert.Equal("On Hand: 11", viewModel.OnHandText);
        Assert.Single(viewModel.RecentMovements);
        Assert.Equal("StockIn", viewModel.RecentMovements[0].TypeText);
        Assert.Equal("+11", viewModel.RecentMovements[0].QuantityDeltaText);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(1, productService.FindBySkuCallCount);
    }

    /// <summary>
    /// Verifies lookup reports a user-facing error when barcode/SKU does not resolve to a product.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenLookupReturnsNull_ShouldSetErrorAndSkipInventoryReads()
    {
        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService
        {
            NextBarcodeLookup = null,
            NextSkuLookup = null
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "UNKNOWN-SKU"
        };

        await viewModel.LookupProductAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("No product found.", viewModel.StatusMessage);
        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(1, productService.FindBySkuCallCount);
        Assert.Equal(0, inventoryService.GetOnHandCallCount);
        Assert.Equal(0, inventoryService.GetMovementsCallCount);
    }

    /// <summary>
    /// Verifies a second lookup request is ignored while the first lookup is still in progress.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenAlreadyBusy_ShouldSkipSecondLookup()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService
        {
            FindByBarcodeHandler = async (barcode, cancellationToken) =>
            {
                _ = barcode;
                _ = cancellationToken;
                started.TrySetResult(true);
                await release.Task;
                return null;
            }
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "SKU-BUSY"
        };

        Task firstCall = viewModel.LookupProductAsync();
        await started.Task;

        await viewModel.LookupProductAsync();

        release.TrySetResult(true);
        await firstCall;

        Assert.Equal(1, productService.FindByBarcodeCallCount);
        Assert.Equal(1, productService.FindBySkuCallCount);
    }

    /// <summary>
    /// Verifies lookup exceptions are surfaced as status errors and busy state is cleared.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenProductLookupThrows_ShouldSetErrorAndClearBusy()
    {
        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService
        {
            FindByBarcodeException = new InvalidOperationException("lookup failed")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "SKU-ERR"
        };

        await viewModel.LookupProductAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("lookup failed", viewModel.StatusMessage);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies lookup exceptions with blank messages use the default inventory error message.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenProductLookupThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService
        {
            FindByBarcodeException = new InvalidOperationException("   ")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "SKU-BLANK"
        };

        await viewModel.LookupProductAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Inventory operation failed.", viewModel.StatusMessage);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies inventory-refresh exceptions from on-hand lookup are surfaced with the original error message.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenGetOnHandThrows_ShouldSetSpecificErrorAndSkipMovementLoad()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService
        {
            GetOnHandException = new InvalidOperationException("on-hand failed")
        };
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("on-hand failed", viewModel.StatusMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Equal(1, inventoryService.GetOnHandCallCount);
        Assert.Equal(0, inventoryService.GetMovementsCallCount);
    }

    /// <summary>
    /// Verifies inventory-refresh exceptions with blank messages from on-hand lookup use default inventory error text.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenGetOnHandThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService
        {
            GetOnHandException = new InvalidOperationException(" ")
        };
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Inventory operation failed.", viewModel.StatusMessage);
        Assert.False(viewModel.IsBusy);
        Assert.Equal(1, inventoryService.GetOnHandCallCount);
        Assert.Equal(0, inventoryService.GetMovementsCallCount);
    }

    /// <summary>
    /// Verifies inventory-refresh exceptions with blank messages use the default inventory error text.
    /// </summary>
    [Fact]
    public async Task LookupProductAsync_WhenInventoryRefreshThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService
        {
            GetMovementsException = new InvalidOperationException(" ")
        };
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Inventory operation failed.", viewModel.StatusMessage);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies adjustments require manager authorization.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenUserIsNotManager_ShouldSetErrorAndSkipWrites()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService { AssignedBranchId = "branch-1" };
        var authService = new FakeAuthService(new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();
        viewModel.AdjustmentQuantityInput = "-2";
        viewModel.AdjustmentReasonInput = "damage";

        await viewModel.ApplyAdjustmentAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Manager sign-in is required for adjustments.", viewModel.StatusMessage);
        Assert.Equal(0, inventoryService.RecordMovementCallCount);
        Assert.Equal(0, auditService.WriteCallCount);
    }

    /// <summary>
    /// Verifies adjustment is denied when no active session exists.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenNoSession_ShouldSetErrorAndSkipWrites()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService { AssignedBranchId = "branch-1" };
        var authService = new FakeAuthService(session: null);
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();
        viewModel.AdjustmentQuantityInput = "-2";
        viewModel.AdjustmentReasonInput = "damage";

        await viewModel.ApplyAdjustmentAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Manager sign-in is required for adjustments.", viewModel.StatusMessage);
        Assert.Equal(0, inventoryService.RecordMovementCallCount);
        Assert.Equal(0, auditService.WriteCallCount);
    }

    /// <summary>
    /// Verifies valid manager adjustments persist movement, write audit logs, and clear inputs.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenManagerAndValidInput_ShouldPersistAndAudit()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService { OnHand = 8 };
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService { AssignedBranchId = "branch-1" };
        var authService = new FakeAuthService(new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();
        viewModel.AdjustmentQuantityInput = "-2";
        viewModel.AdjustmentReasonInput = "damage";

        await viewModel.ApplyAdjustmentAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Adjustment recorded.", viewModel.StatusMessage);
        Assert.Equal(string.Empty, viewModel.AdjustmentQuantityInput);
        Assert.Equal(string.Empty, viewModel.AdjustmentReasonInput);

        Assert.Equal(1, inventoryService.RecordMovementCallCount);
        Assert.NotNull(inventoryService.LastRecordedMovement);
        Assert.Equal("branch-1", inventoryService.LastRecordedMovement!.BranchId);
        Assert.Equal("product-1", inventoryService.LastRecordedMovement.ProductId);
        Assert.Equal(InventoryMovementType.Adjustment, inventoryService.LastRecordedMovement.MovementType);
        Assert.Equal(-2, inventoryService.LastRecordedMovement.QuantityDelta);
        Assert.Equal("damage", inventoryService.LastRecordedMovement.ReasonCode);

        Assert.Equal(1, auditService.WriteCallCount);
        Assert.NotNull(auditService.LastRequest);
        Assert.Equal("inventory.adjustment", auditService.LastRequest!.Action);
        Assert.Equal("manager-1", auditService.LastRequest.ActorUserId);
        Assert.Equal(RoleType.Manager, auditService.LastRequest.ActorRole);
        Assert.Equal("inventory_movement", auditService.LastRequest.EntityType);
    }

    /// <summary>
    /// Verifies variant adjustments persist selected variant ID and include it in audit details.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenVariantSelected_ShouldPersistVariantIdAndAuditDetails()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));
        var variant = new ProductVariant(
            id: "variant-1",
            productId: "product-1",
            sku: "MILK-L",
            attribute1Name: "Size",
            attribute1Value: "Large",
            attribute2Name: null,
            attribute2Value: null);

        var inventoryService = new FakeInventoryService { OnHand = 8 };
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, variant, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService { AssignedBranchId = "branch-1" };
        var authService = new FakeAuthService(new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();
        viewModel.AdjustmentQuantityInput = "-2";
        viewModel.AdjustmentReasonInput = "damage";

        await viewModel.ApplyAdjustmentAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.NotNull(inventoryService.LastRecordedMovement);
        Assert.Equal("variant-1", inventoryService.LastRecordedMovement!.ProductVariantId);
        Assert.NotNull(auditService.LastRequest);
        Assert.Contains("variant=variant-1", auditService.LastRequest!.Details, StringComparison.Ordinal);
    }

    /// <summary>
    /// Verifies a second adjustment request is ignored while a first adjustment is in progress.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenAlreadyBusy_ShouldSkipSecondAdjustment()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        int branchLookupCallCount = 0;

        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService { OnHand = 8 };
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService
        {
            AssignedBranchId = "branch-1",
            GetAssignedBranchIdHandler = async cancellationToken =>
            {
                _ = cancellationToken;
                branchLookupCallCount++;
                if (branchLookupCallCount == 2)
                {
                    started.TrySetResult(true);
                    await release.Task;
                }

                return "branch-1";
            }
        };
        var authService = new FakeAuthService(new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();
        viewModel.AdjustmentQuantityInput = "-2";
        viewModel.AdjustmentReasonInput = "damage";

        Task firstCall = viewModel.ApplyAdjustmentAsync();
        await started.Task;

        await viewModel.ApplyAdjustmentAsync();

        release.TrySetResult(true);
        await firstCall;

        Assert.Equal(1, inventoryService.RecordMovementCallCount);
        Assert.Equal(1, auditService.WriteCallCount);
    }

    /// <summary>
    /// Verifies adjustment fails when no product has been selected.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenNoProductSelected_ShouldSetErrorAndSkipWrites()
    {
        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService();
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            AdjustmentQuantityInput = "-2",
            AdjustmentReasonInput = "damage"
        };

        await viewModel.ApplyAdjustmentAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Select a product first.", viewModel.StatusMessage);
        Assert.Equal(0, inventoryService.RecordMovementCallCount);
        Assert.Equal(0, auditService.WriteCallCount);
    }

    /// <summary>
    /// Verifies adjustment quantity must be a non-zero integer after selecting a product.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenQuantityIsInvalid_ShouldSetErrorAndSkipWrites()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();

        viewModel.AdjustmentQuantityInput = "0";
        viewModel.AdjustmentReasonInput = "recount";

        await viewModel.ApplyAdjustmentAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Adjustment quantity must be a non-zero integer.", viewModel.StatusMessage);
        Assert.Equal(0, inventoryService.RecordMovementCallCount);
        Assert.Equal(0, auditService.WriteCallCount);
    }

    /// <summary>
    /// Verifies adjustment requires a non-empty reason after selecting product and quantity.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenReasonIsEmpty_ShouldSetErrorAndSkipWrites()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();

        viewModel.AdjustmentQuantityInput = "-2";
        viewModel.AdjustmentReasonInput = "   ";

        await viewModel.ApplyAdjustmentAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Adjustment reason is required.", viewModel.StatusMessage);
        Assert.Equal(0, inventoryService.RecordMovementCallCount);
        Assert.Equal(0, auditService.WriteCallCount);
    }

    /// <summary>
    /// Verifies movement write exceptions are surfaced and audit is not written.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenRecordMovementThrows_ShouldSetErrorAndSkipAudit()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService
        {
            RecordMovementException = new InvalidOperationException("write failed")
        };
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();

        viewModel.AdjustmentQuantityInput = "-2";
        viewModel.AdjustmentReasonInput = "damage";

        await viewModel.ApplyAdjustmentAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("write failed", viewModel.StatusMessage);
        Assert.Equal(1, inventoryService.RecordMovementCallCount);
        Assert.Equal(0, auditService.WriteCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies audit-write failures are surfaced after movement write has occurred.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenAuditWriteThrows_ShouldSetErrorAfterMovementWrite()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var auditService = new FakeAuditService
        {
            WriteException = new InvalidOperationException("audit failed")
        };

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();
        viewModel.AdjustmentQuantityInput = "-2";
        viewModel.AdjustmentReasonInput = "damage";

        await viewModel.ApplyAdjustmentAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("audit failed", viewModel.StatusMessage);
        Assert.Equal(1, inventoryService.RecordMovementCallCount);
        Assert.Equal(1, auditService.WriteCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies blank-message audit failures use default inventory error text while preserving movement write.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenAuditWriteThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService();
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var auditService = new FakeAuditService
        {
            WriteException = new InvalidOperationException(" ")
        };

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();
        viewModel.AdjustmentQuantityInput = "-2";
        viewModel.AdjustmentReasonInput = "damage";

        await viewModel.ApplyAdjustmentAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Inventory operation failed.", viewModel.StatusMessage);
        Assert.Equal(1, inventoryService.RecordMovementCallCount);
        Assert.Equal(1, auditService.WriteCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies adjustment exceptions with blank messages use the default inventory error text.
    /// </summary>
    [Fact]
    public async Task ApplyAdjustmentAsync_WhenRecordMovementThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(1200, "USD"));

        var inventoryService = new FakeInventoryService
        {
            RecordMovementException = new InvalidOperationException(" ")
        };
        var productService = new FakeProductService
        {
            NextBarcodeLookup = new ProductLookupResult(product, null, new Money(1200, "USD"), "111111")
        };
        var settingsService = new FakeSettingsService();
        var authService = new FakeAuthService(new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var auditService = new FakeAuditService();

        var viewModel = new InventoryPageViewModel(
            inventoryService,
            productService,
            settingsService,
            authService,
            auditService)
        {
            ScanOrSkuInput = "111111"
        };

        await viewModel.LookupProductAsync();
        viewModel.AdjustmentQuantityInput = "-2";
        viewModel.AdjustmentReasonInput = "damage";

        await viewModel.ApplyAdjustmentAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Inventory operation failed.", viewModel.StatusMessage);
        Assert.Equal(1, inventoryService.RecordMovementCallCount);
        Assert.Equal(0, auditService.WriteCallCount);
    }

    private sealed class FakeInventoryService : IInventoryService
    {
        public int OnHand { get; set; } = 0;

        public IReadOnlyList<InventoryMovement> Movements { get; set; } = Array.Empty<InventoryMovement>();

        public Exception? RecordMovementException { get; set; }

        public Exception? GetOnHandException { get; set; }

        public Exception? GetMovementsException { get; set; }

        public int RecordMovementCallCount { get; private set; }

        public InventoryMovement? LastRecordedMovement { get; private set; }

        public int GetOnHandCallCount { get; private set; }

        public int GetMovementsCallCount { get; private set; }

        public Task RecordMovementAsync(InventoryMovement movement, CancellationToken cancellationToken = default)
        {
            RecordMovementCallCount++;
            LastRecordedMovement = movement;

             if (RecordMovementException is not null)
            {
                throw RecordMovementException;
            }

            return Task.CompletedTask;
        }

        public Task<int> GetOnHandAsync(
            string branchId,
            string productId,
            string? productVariantId = null,
            CancellationToken cancellationToken = default)
        {
            GetOnHandCallCount++;

            if (GetOnHandException is not null)
            {
                throw GetOnHandException;
            }

            return Task.FromResult(OnHand);
        }

        public Task<IReadOnlyList<InventoryMovement>> GetMovementsAsync(
            string branchId,
            DateTime fromUtc,
            DateTime toUtc,
            CancellationToken cancellationToken = default)
        {
            GetMovementsCallCount++;

            if (GetMovementsException is not null)
            {
                throw GetMovementsException;
            }

            return Task.FromResult(Movements);
        }

        public Task<IReadOnlyList<LowStockItemSnapshot>> GetLowStockAsync(
            string branchId,
            int maxResults = 100,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<LowStockItemSnapshot>>(Array.Empty<LowStockItemSnapshot>());
        }
    }

    private sealed class FakeProductService : IProductService
    {
        public ProductLookupResult? NextBarcodeLookup { get; set; }

        public ProductLookupResult? NextSkuLookup { get; set; }

        public Exception? FindByBarcodeException { get; set; }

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
            return Task.FromResult(NextSkuLookup);
        }

        public Task<IReadOnlyList<ProductLookupResult>> SearchAsync(string query, int take = 25, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<ProductLookupResult>>(Array.Empty<ProductLookupResult>());
        }

        public Task<IReadOnlyList<ProductVariant>> GetVariantsAsync(string productId, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<ProductVariant>>(Array.Empty<ProductVariant>());
        }
    }

    private sealed class FakeSettingsService : ISettingsService
    {
        public string AssignedBranchId { get; set; } = "branch-default";

        public Func<CancellationToken, Task<string>>? GetAssignedBranchIdHandler { get; set; }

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
            return Task.FromResult<TaxRule?>(new TaxRule("VAT", 500, false));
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
            if (GetAssignedBranchIdHandler is not null)
            {
                return GetAssignedBranchIdHandler(cancellationToken);
            }

            return Task.FromResult(AssignedBranchId);
        }

        public Task<string> GetAssignedRegisterIdAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult("register-default");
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

    private sealed class FakeAuditService : IAuditService
    {
        public int WriteCallCount { get; private set; }

        public AuditWriteRequest? LastRequest { get; private set; }

        public Exception? WriteException { get; set; }

        public Task<string> WriteAsync(AuditWriteRequest request, CancellationToken cancellationToken = default)
        {
            WriteCallCount++;
            LastRequest = request;

            if (WriteException is not null)
            {
                throw WriteException;
            }

            return Task.FromResult("audit-1");
        }
    }
}
