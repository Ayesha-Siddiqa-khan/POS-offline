// -----------------------------------------------------------------------------
// File: ViewModels/ReportsPageViewModelTests.cs
// Purpose: Verifies ReportsPageViewModel behavior with injected service fakes.
// Scope: Step 22 baseline viewmodel unit-test coverage for reporting workflows.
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
/// Tests for <see cref="ReportsPageViewModel"/>.
/// </summary>
    public sealed class ReportsPageViewModelTests
{
    /// <summary>
    /// Verifies initialize delegates to refresh and requires an active signed-in session.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenNoSession_ShouldSetErrorAndSkipDataLoad()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(session: null);
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.InitializeAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Sign in is required to access reports.", viewModel.StatusMessage);
        Assert.Equal(0, reportService.SalesSummaryCallCount);
        Assert.Equal(0, reportService.InventorySummaryCallCount);
    }

    /// <summary>
    /// Verifies initialize delegates to refresh and enforces manager authorization.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenUserIsNotManager_ShouldSetErrorAndSkipDataLoad()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.InitializeAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Manager sign-in is required to access reports.", viewModel.StatusMessage);
        Assert.Equal(0, reportService.SalesSummaryCallCount);
        Assert.Equal(0, reportService.InventorySummaryCallCount);
    }

    /// <summary>
    /// Verifies initialize delegates to refresh and populates report summary for managers.
    /// </summary>
    [Fact]
    public async Task InitializeAsync_WhenManager_ShouldPopulateSummaryProperties()
    {
        var reportService = new FakeReportService
        {
            SalesSummary = new SalesReportSnapshot(
                new Money(1500, "USD"),
                new Money(75, "USD"),
                new Money(1425, "USD"),
                CompletedSaleCount: 3,
                VoidedSaleCount: 0,
                RefundedSaleCount: 1,
                CashPaymentTotal: new Money(1000, "USD"),
                ManualCardPaymentTotal: new Money(500, "USD"),
                CashPaymentCount: 2,
                ManualCardPaymentCount: 1),
            InventorySummary = new InventoryReportSnapshot(
                DistinctProductCount: 4,
                TotalMovementCount: 9,
                NetQuantityDelta: -2)
        };
        var settingsService = new FakeSettingsService
        {
            AssignedBranchId = "branch-init",
            AssignedRegisterId = "register-init",
            CurrencyCode = "USD"
        };
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService
        {
            LowStockItems =
            [
                new LowStockItemSnapshot("product-init", "SKU-INIT", "Init Product", 2, 5)
            ]
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.InitializeAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Reports updated.", viewModel.StatusMessage);
        Assert.Equal("USD 15.00", viewModel.GrossSalesText);
        Assert.Equal("USD 0.75", viewModel.TaxText);
        Assert.Equal("USD 14.25", viewModel.NetSalesText);
        Assert.Equal("3", viewModel.CompletedSalesCountText);
        Assert.Equal("0", viewModel.VoidedSalesCountText);
        Assert.Equal("1", viewModel.RefundedSalesCountText);
        Assert.Equal("4", viewModel.InventoryDistinctProductsText);
        Assert.Equal("9", viewModel.InventoryMovementCountText);
        Assert.Equal("-2", viewModel.InventoryNetDeltaText);
        Assert.Single(viewModel.LowStockItems);
        Assert.Equal("Init Product", viewModel.LowStockItems[0].Name);
        Assert.Equal(1, reportService.SalesSummaryCallCount);
        Assert.Equal(1, reportService.InventorySummaryCallCount);
    }

    /// <summary>
    /// Verifies manager authorization is required before report refresh runs.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_WhenUserIsNotManager_ShouldSetErrorAndSkipDataLoad()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.RefreshAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Contains("Manager sign-in is required", viewModel.StatusMessage, StringComparison.Ordinal);
        Assert.Equal(0, reportService.SalesSummaryCallCount);
        Assert.Equal(0, reportService.InventorySummaryCallCount);
    }

    /// <summary>
    /// Verifies refresh requires an active signed-in session before report loading.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_WhenNoSession_ShouldSetErrorAndSkipDataLoad()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(session: null);
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.RefreshAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Sign in is required to access reports.", viewModel.StatusMessage);
        Assert.Equal(0, reportService.SalesSummaryCallCount);
        Assert.Equal(0, reportService.InventorySummaryCallCount);
    }

    /// <summary>
    /// Verifies refresh applies report snapshots and low-stock rows for manager sessions.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_WhenManager_ShouldPopulateSummaryProperties()
    {
        var reportService = new FakeReportService
        {
            SalesSummary = new SalesReportSnapshot(
                new Money(12500, "USD"),
                new Money(500, "USD"),
                new Money(12000, "USD"),
                CompletedSaleCount: 7,
                VoidedSaleCount: 1,
                RefundedSaleCount: 2,
                CashPaymentTotal: new Money(9000, "USD"),
                ManualCardPaymentTotal: new Money(3500, "USD"),
                CashPaymentCount: 5,
                ManualCardPaymentCount: 4),
            InventorySummary = new InventoryReportSnapshot(
                DistinctProductCount: 2,
                TotalMovementCount: 6,
                NetQuantityDelta: -4)
        };

        var settingsService = new FakeSettingsService
        {
            AssignedBranchId = "branch-a",
            AssignedRegisterId = "register-1",
            CurrencyCode = "USD"
        };

        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService
        {
            LowStockItems =
            [
                new LowStockItemSnapshot("product-1", "SKU-1", "Milk", 3, 5),
                new LowStockItemSnapshot("product-2", "SKU-2", "Bread", 2, 4)
            ]
        };

        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            ReportDate = new DateTime(2026, 2, 12),
            SearchText = "milk",
            IncludeVoidedSales = false,
            IncludeRefundedSales = true
        };

        await viewModel.RefreshAsync();

        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Reports updated.", viewModel.StatusMessage);
        Assert.Equal("USD 125.00", viewModel.GrossSalesText);
        Assert.Equal("USD 5.00", viewModel.TaxText);
        Assert.Equal("USD 120.00", viewModel.NetSalesText);
        Assert.Equal("7", viewModel.CompletedSalesCountText);
        Assert.Equal("1", viewModel.VoidedSalesCountText);
        Assert.Equal("2", viewModel.RefundedSalesCountText);
        Assert.Equal("USD 90.00", viewModel.CashPaymentsTotalText);
        Assert.Equal("USD 35.00", viewModel.ManualCardPaymentsTotalText);
        Assert.Equal("5", viewModel.CashPaymentsCountText);
        Assert.Equal("4", viewModel.ManualCardPaymentsCountText);

        Assert.Equal("2", viewModel.InventoryDistinctProductsText);
        Assert.Equal("6", viewModel.InventoryMovementCountText);
        Assert.Equal("-4", viewModel.InventoryNetDeltaText);

        Assert.Equal(2, viewModel.LowStockItems.Count);
        Assert.Equal("Milk", viewModel.LowStockItems[0].Name);
        Assert.Equal("SKU-1", viewModel.LowStockItems[0].Sku);

        Assert.Equal(1, reportService.SalesSummaryCallCount);
        Assert.Equal(1, reportService.InventorySummaryCallCount);
        Assert.Equal("branch-a", reportService.LastSalesFilter?.BranchId);
        Assert.Equal("register-1", reportService.LastSalesFilter?.RegisterId);
        Assert.Equal("milk", reportService.LastSalesFilter?.SearchText);
        Assert.False(reportService.LastSalesFilter?.IncludeVoidedSales ?? true);
        Assert.True(reportService.LastSalesFilter?.IncludeRefundedSales ?? false);
        Assert.Equal("branch-a", reportService.LastInventoryFilter?.BranchId);
    }

    /// <summary>
    /// Verifies CSV export returns generated path and forwards report payload.
    /// </summary>
    [Fact]
    public async Task ExportCsvAsync_WhenManager_ShouldReturnFilePathAndUpdateStatus()
    {
        var reportService = new FakeReportService
        {
            SalesSummary = new SalesReportSnapshot(
                new Money(2000, "USD"),
                new Money(100, "USD"),
                new Money(1900, "USD"),
                CompletedSaleCount: 2,
                VoidedSaleCount: 0,
                RefundedSaleCount: 0,
                CashPaymentTotal: new Money(2000, "USD"),
                ManualCardPaymentTotal: new Money(0, "USD"),
                CashPaymentCount: 2,
                ManualCardPaymentCount: 0),
            InventorySummary = new InventoryReportSnapshot(1, 2, -1)
        };

        var settingsService = new FakeSettingsService
        {
            AssignedBranchId = "branch-default",
            AssignedRegisterId = "register-default",
            CurrencyCode = "USD"
        };

        var exportService = new FakeReportExportService
        {
            NextResult = new ReportExportResult(
                filePath: @"C:\exports\daily_report_20260212.csv",
                fileName: "daily_report_20260212.csv",
                sizeBytes: 512,
                exportedAtUtc: DateTime.UtcNow)
        };

        var inventoryService = new FakeInventoryService
        {
            LowStockItems =
            [
                new LowStockItemSnapshot("product-1", "SKU-1", "Milk", 3, 5)
            ]
        };

        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        string? exportedPath = await viewModel.ExportCsvAsync();

        Assert.Equal(@"C:\exports\daily_report_20260212.csv", exportedPath);
        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Report exported: daily_report_20260212.csv", viewModel.StatusMessage);
        Assert.NotNull(exportService.LastRequest);
        Assert.Equal("USD", exportService.LastRequest!.CurrencyCode);
        Assert.Single(exportService.LastRequest.LowStockItems);
        Assert.Equal("SKU-1", exportService.LastRequest.LowStockItems[0].Sku);
    }

    /// <summary>
    /// Verifies export requires manager authorization.
    /// </summary>
    [Fact]
    public async Task ExportCsvAsync_WhenUserIsNotManager_ShouldSetErrorAndSkipExport()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        string? exportedPath = await viewModel.ExportCsvAsync();

        Assert.Null(exportedPath);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Manager sign-in is required to access reports.", viewModel.StatusMessage);
        Assert.Null(exportService.LastRequest);
        Assert.Equal(0, reportService.SalesSummaryCallCount);
    }

    /// <summary>
    /// Verifies export requires an active signed-in session.
    /// </summary>
    [Fact]
    public async Task ExportCsvAsync_WhenNoSession_ShouldSetErrorAndSkipExport()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(session: null);
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        string? exportedPath = await viewModel.ExportCsvAsync();

        Assert.Null(exportedPath);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Sign in is required to access reports.", viewModel.StatusMessage);
        Assert.Null(exportService.LastRequest);
        Assert.Equal(0, reportService.SalesSummaryCallCount);
    }

    /// <summary>
    /// Verifies refresh surfaces report-service failures as status errors.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_WhenReportServiceThrows_ShouldSetErrorStatus()
    {
        var reportService = new FakeReportService
        {
            SalesSummaryException = new InvalidOperationException("report source unavailable")
        };
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.RefreshAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("report source unavailable", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies inventory-summary failures are surfaced as status errors during refresh.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_WhenInventorySummaryThrows_ShouldSetErrorStatus()
    {
        var reportService = new FakeReportService
        {
            InventorySummaryException = new InvalidOperationException("inventory summary unavailable")
        };
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.RefreshAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("inventory summary unavailable", viewModel.StatusMessage);
        Assert.Equal(1, reportService.SalesSummaryCallCount);
        Assert.Equal(1, reportService.InventorySummaryCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies refresh returns immediately when operation is already running.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_WhenAlreadyBusy_ShouldSkipSecondRefresh()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        AuthSession session = new("manager-1", "manager", RoleType.Manager, DateTime.UtcNow);

        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(session)
        {
            GetCurrentSessionHandler = async cancellationToken =>
            {
                _ = cancellationToken;
                started.TrySetResult(true);
                await release.Task;
                return session;
            }
        };
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        Task firstCall = viewModel.RefreshAsync();
        await started.Task;

        await viewModel.RefreshAsync();

        release.TrySetResult(true);
        await firstCall;

        Assert.Equal(1, authService.GetCurrentSessionCallCount);
        Assert.Equal(1, reportService.SalesSummaryCallCount);
    }

    /// <summary>
    /// Verifies export returns null when operation is already running.
    /// </summary>
    [Fact]
    public async Task ExportCsvAsync_WhenAlreadyBusy_ShouldReturnNullAndSkipSecondExport()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        AuthSession session = new("manager-1", "manager", RoleType.Manager, DateTime.UtcNow);

        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(session)
        {
            GetCurrentSessionHandler = async cancellationToken =>
            {
                _ = cancellationToken;
                started.TrySetResult(true);
                await release.Task;
                return session;
            }
        };
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        Task<string?> firstCall = viewModel.ExportCsvAsync();
        await started.Task;

        string? secondResult = await viewModel.ExportCsvAsync();

        release.TrySetResult(true);
        string? firstResult = await firstCall;

        Assert.Null(secondResult);
        Assert.NotNull(firstResult);
        Assert.Equal(1, authService.GetCurrentSessionCallCount);
        Assert.NotNull(exportService.LastRequest);
    }

    /// <summary>
    /// Verifies export returns null and preserves explicit error text when inventory summary loading fails.
    /// </summary>
    [Fact]
    public async Task ExportCsvAsync_WhenInventorySummaryThrows_ShouldSetErrorAndSkipExport()
    {
        var reportService = new FakeReportService
        {
            InventorySummaryException = new InvalidOperationException("inventory summary failed")
        };
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        string? exportedPath = await viewModel.ExportCsvAsync();

        Assert.Null(exportedPath);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("inventory summary failed", viewModel.StatusMessage);
        Assert.Null(exportService.LastRequest);
        Assert.Equal(1, reportService.SalesSummaryCallCount);
        Assert.Equal(1, reportService.InventorySummaryCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies export-service failures are surfaced as status errors.
    /// </summary>
    [Fact]
    public async Task ExportCsvAsync_WhenExportServiceThrows_ShouldSetErrorAndReturnNull()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService
        {
            ExportException = new InvalidOperationException("export failed")
        };
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        string? exportedPath = await viewModel.ExportCsvAsync();

        Assert.Null(exportedPath);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("export failed", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies refresh uses default status error text when service throws with a blank message.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_WhenReportServiceThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var reportService = new FakeReportService
        {
            SalesSummaryException = new InvalidOperationException(" ")
        };
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.RefreshAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Unable to load reports.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies blank inventory-summary failures use default report error text.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_WhenInventorySummaryThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var reportService = new FakeReportService
        {
            InventorySummaryException = new InvalidOperationException(" ")
        };
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.RefreshAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Unable to load reports.", viewModel.StatusMessage);
        Assert.Equal(1, reportService.SalesSummaryCallCount);
        Assert.Equal(1, reportService.InventorySummaryCallCount);
        Assert.Equal(0, inventoryService.GetLowStockCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies low-stock load failures with explicit messages are surfaced during refresh.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_WhenLowStockLoadThrows_ShouldSetSpecificErrorStatus()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService
        {
            LowStockException = new InvalidOperationException("low stock load failed")
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.RefreshAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("low stock load failed", viewModel.StatusMessage);
        Assert.Equal(1, reportService.SalesSummaryCallCount);
        Assert.Equal(1, reportService.InventorySummaryCallCount);
        Assert.Equal(1, inventoryService.GetLowStockCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies blank low-stock load failures use default report error text.
    /// </summary>
    [Fact]
    public async Task RefreshAsync_WhenLowStockLoadThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService
        {
            LowStockException = new InvalidOperationException(" ")
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        await viewModel.RefreshAsync();

        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Unable to load reports.", viewModel.StatusMessage);
        Assert.Equal(1, inventoryService.GetLowStockCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies export uses default status error text when export service throws with blank message.
    /// </summary>
    [Fact]
    public async Task ExportCsvAsync_WhenExportServiceThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService
        {
            ExportException = new InvalidOperationException("   ")
        };
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        string? exportedPath = await viewModel.ExportCsvAsync();

        Assert.Null(exportedPath);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Unable to load reports.", viewModel.StatusMessage);
    }

    /// <summary>
    /// Verifies export handles low-stock load failures by surfacing explicit errors and skipping file output.
    /// </summary>
    [Fact]
    public async Task ExportCsvAsync_WhenLowStockLoadThrows_ShouldSetErrorAndSkipExport()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService
        {
            LowStockException = new InvalidOperationException("low stock export failed")
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        string? exportedPath = await viewModel.ExportCsvAsync();

        Assert.Null(exportedPath);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("low stock export failed", viewModel.StatusMessage);
        Assert.Equal(1, reportService.SalesSummaryCallCount);
        Assert.Equal(1, reportService.InventorySummaryCallCount);
        Assert.Equal(1, inventoryService.GetLowStockCallCount);
        Assert.Null(exportService.LastRequest);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies export uses default report error text when low-stock load fails with a blank message.
    /// </summary>
    [Fact]
    public async Task ExportCsvAsync_WhenLowStockLoadThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService
        {
            LowStockException = new InvalidOperationException(" ")
        };
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService);

        string? exportedPath = await viewModel.ExportCsvAsync();

        Assert.Null(exportedPath);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Unable to load reports.", viewModel.StatusMessage);
        Assert.Equal(1, reportService.SalesSummaryCallCount);
        Assert.Equal(1, reportService.InventorySummaryCallCount);
        Assert.Equal(1, inventoryService.GetLowStockCallCount);
        Assert.Null(exportService.LastRequest);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies void action requires a sale identifier before calling sales service.
    /// </summary>
    [Fact]
    public async Task VoidSaleAsync_WhenSaleIdIsMissing_ShouldSetErrorAndSkipServiceCall()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "   "
        };

        bool result = await viewModel.VoidSaleAsync();

        Assert.False(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Enter a sale ID for void/refund actions.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.VoidCallCount);
    }

    /// <summary>
    /// Verifies refund action requires a sale identifier before calling sales service.
    /// </summary>
    [Fact]
    public async Task MarkSaleFullyRefundedAsync_WhenSaleIdIsMissing_ShouldSetErrorAndSkipServiceCall()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "   "
        };

        bool result = await viewModel.MarkSaleFullyRefundedAsync();

        Assert.False(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Enter a sale ID for void/refund actions.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.MarkRefundedCallCount);
    }

    /// <summary>
    /// Verifies manager-approved void forwards trimmed sale ID and actor metadata to sales service.
    /// </summary>
    [Fact]
    public async Task VoidSaleAsync_WhenManagerAndSaleIdProvided_ShouldCallSalesServiceAndSetStatus()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-7", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = " sale-1001 "
        };

        bool result = await viewModel.VoidSaleAsync();

        Assert.True(result);
        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Sale voided: sale-1001", viewModel.StatusMessage);
        Assert.Equal(1, salesService.VoidCallCount);
        Assert.Equal("sale-1001", salesService.LastVoidSaleId);
        Assert.Equal("manager-7", salesService.LastVoidManagerUserId);
        Assert.NotNull(salesService.LastVoidCurrentUtc);
    }

    /// <summary>
    /// Verifies manager-approved full refund uses sales service refund API with full-refund flag.
    /// </summary>
    [Fact]
    public async Task MarkSaleFullyRefundedAsync_WhenManagerAndSaleIdProvided_ShouldCallSalesServiceAndSetStatus()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-3", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = " sale-2002 "
        };

        bool result = await viewModel.MarkSaleFullyRefundedAsync();

        Assert.True(result);
        Assert.False(viewModel.HasStatusError);
        Assert.Equal("Sale marked fully refunded: sale-2002", viewModel.StatusMessage);
        Assert.Equal(1, salesService.MarkRefundedCallCount);
        Assert.Equal("sale-2002", salesService.LastMarkedRefundSaleId);
        Assert.Equal("manager-3", salesService.LastMarkedRefundManagerUserId);
        Assert.True(salesService.LastMarkedRefundIsFullyRefunded);
    }

    /// <summary>
    /// Verifies void action enforces manager authorization.
    /// </summary>
    [Fact]
    public async Task VoidSaleAsync_WhenUserIsNotManager_ShouldSetErrorAndSkipServiceCall()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-1", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "sale-403"
        };

        bool result = await viewModel.VoidSaleAsync();

        Assert.False(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Manager sign-in is required to access reports.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.VoidCallCount);
    }

    /// <summary>
    /// Verifies refund action requires an active signed-in session.
    /// </summary>
    [Fact]
    public async Task MarkSaleFullyRefundedAsync_WhenNoSession_ShouldSetErrorAndSkipServiceCall()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(session: null);
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "sale-404"
        };

        bool result = await viewModel.MarkSaleFullyRefundedAsync();

        Assert.False(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Sign in is required to access reports.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.MarkRefundedCallCount);
    }

    /// <summary>
    /// Verifies void action requires an active signed-in session.
    /// </summary>
    [Fact]
    public async Task VoidSaleAsync_WhenNoSession_ShouldSetErrorAndSkipServiceCall()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(session: null);
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "sale-405"
        };

        bool result = await viewModel.VoidSaleAsync();

        Assert.False(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Sign in is required to access reports.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.VoidCallCount);
    }

    /// <summary>
    /// Verifies refund action enforces manager authorization.
    /// </summary>
    [Fact]
    public async Task MarkSaleFullyRefundedAsync_WhenUserIsNotManager_ShouldSetErrorAndSkipServiceCall()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("cashier-2", "cashier", RoleType.Cashier, DateTime.UtcNow));
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "sale-406"
        };

        bool result = await viewModel.MarkSaleFullyRefundedAsync();

        Assert.False(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Manager sign-in is required to access reports.", viewModel.StatusMessage);
        Assert.Equal(0, salesService.MarkRefundedCallCount);
    }

    /// <summary>
    /// Verifies void action ignores a second request while the first operation is in progress.
    /// </summary>
    [Fact]
    public async Task VoidSaleAsync_WhenAlreadyBusy_ShouldReturnFalseWithoutSecondServiceCall()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        AuthSession session = new("manager-1", "manager", RoleType.Manager, DateTime.UtcNow);

        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(session)
        {
            GetCurrentSessionHandler = async cancellationToken =>
            {
                _ = cancellationToken;
                started.TrySetResult(true);
                await release.Task;
                return session;
            }
        };
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "sale-9001"
        };

        Task<bool> firstCall = viewModel.VoidSaleAsync();
        await started.Task;

        bool secondResult = await viewModel.VoidSaleAsync();

        release.TrySetResult(true);
        bool firstResult = await firstCall;

        Assert.True(firstResult);
        Assert.False(secondResult);
        Assert.Equal(1, salesService.VoidCallCount);
    }

    /// <summary>
    /// Verifies refund action ignores a second request while the first operation is in progress.
    /// </summary>
    [Fact]
    public async Task MarkSaleFullyRefundedAsync_WhenAlreadyBusy_ShouldReturnFalseWithoutSecondServiceCall()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        AuthSession session = new("manager-1", "manager", RoleType.Manager, DateTime.UtcNow);

        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(session)
        {
            GetCurrentSessionHandler = async cancellationToken =>
            {
                _ = cancellationToken;
                started.TrySetResult(true);
                await release.Task;
                return session;
            }
        };
        var salesService = new FakeSalesService();

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "sale-9002"
        };

        Task<bool> firstCall = viewModel.MarkSaleFullyRefundedAsync();
        await started.Task;

        bool secondResult = await viewModel.MarkSaleFullyRefundedAsync();

        release.TrySetResult(true);
        bool firstResult = await firstCall;

        Assert.True(firstResult);
        Assert.False(secondResult);
        Assert.Equal(1, salesService.MarkRefundedCallCount);
    }

    /// <summary>
    /// Verifies void exceptions with non-blank messages are surfaced directly.
    /// </summary>
    [Fact]
    public async Task VoidSaleAsync_WhenSalesServiceThrows_ShouldSetSpecificErrorText()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService
        {
            VoidException = new InvalidOperationException("void failed")
        };

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "sale-err-void"
        };

        bool result = await viewModel.VoidSaleAsync();

        Assert.False(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("void failed", viewModel.StatusMessage);
        Assert.Equal(1, salesService.VoidCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies refund exceptions with non-blank messages are surfaced directly.
    /// </summary>
    [Fact]
    public async Task MarkSaleFullyRefundedAsync_WhenSalesServiceThrows_ShouldSetSpecificErrorText()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService
        {
            MarkRefundedException = new InvalidOperationException("refund failed")
        };

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "sale-err-refund"
        };

        bool result = await viewModel.MarkSaleFullyRefundedAsync();

        Assert.False(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("refund failed", viewModel.StatusMessage);
        Assert.Equal(1, salesService.MarkRefundedCallCount);
        Assert.False(viewModel.IsBusy);
    }

    /// <summary>
    /// Verifies void/refund exceptions with blank messages use default report error text.
    /// </summary>
    [Fact]
    public async Task VoidSaleAsync_WhenSalesServiceThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService
        {
            VoidException = new InvalidOperationException("  ")
        };

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "sale-blank"
        };

        bool result = await viewModel.VoidSaleAsync();

        Assert.False(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Unable to load reports.", viewModel.StatusMessage);
        Assert.Equal(1, salesService.VoidCallCount);
    }

    /// <summary>
    /// Verifies refund exceptions with blank messages use default report error text.
    /// </summary>
    [Fact]
    public async Task MarkSaleFullyRefundedAsync_WhenSalesServiceThrowsBlankMessage_ShouldUseDefaultErrorText()
    {
        var reportService = new FakeReportService();
        var settingsService = new FakeSettingsService();
        var exportService = new FakeReportExportService();
        var inventoryService = new FakeInventoryService();
        var authService = new FakeAuthService(
            new AuthSession("manager-1", "manager", RoleType.Manager, DateTime.UtcNow));
        var salesService = new FakeSalesService
        {
            MarkRefundedException = new InvalidOperationException(" ")
        };

        var viewModel = new ReportsPageViewModel(
            reportService,
            settingsService,
            exportService,
            inventoryService,
            authService,
            salesService)
        {
            SaleActionSaleIdInput = "sale-blank-refund"
        };

        bool result = await viewModel.MarkSaleFullyRefundedAsync();

        Assert.False(result);
        Assert.True(viewModel.HasStatusError);
        Assert.Equal("Unable to load reports.", viewModel.StatusMessage);
        Assert.Equal(1, salesService.MarkRefundedCallCount);
    }

    private sealed class FakeReportService : IReportService
    {
        public SalesReportSnapshot SalesSummary { get; set; } = new(
            new Money(0, "USD"),
            new Money(0, "USD"),
            new Money(0, "USD"),
            0,
            0,
            0,
            new Money(0, "USD"),
            new Money(0, "USD"),
            0,
            0);

        public InventoryReportSnapshot InventorySummary { get; set; } = new(0, 0, 0);

        public int SalesSummaryCallCount { get; private set; }

        public int InventorySummaryCallCount { get; private set; }

        public Exception? SalesSummaryException { get; set; }

        public Exception? InventorySummaryException { get; set; }

        public ReportFilter? LastSalesFilter { get; private set; }

        public ReportFilter? LastInventoryFilter { get; private set; }

        public Task<SalesReportSnapshot> GetSalesSummaryAsync(
            ReportFilter filter,
            string currencyCode,
            CancellationToken cancellationToken = default)
        {
            SalesSummaryCallCount++;
            LastSalesFilter = filter;

            if (SalesSummaryException is not null)
            {
                throw SalesSummaryException;
            }

            return Task.FromResult(SalesSummary);
        }

        public Task<InventoryReportSnapshot> GetInventorySummaryAsync(
            ReportFilter filter,
            CancellationToken cancellationToken = default)
        {
            InventorySummaryCallCount++;
            LastInventoryFilter = filter;

            if (InventorySummaryException is not null)
            {
                throw InventorySummaryException;
            }

            return Task.FromResult(InventorySummary);
        }
    }

    private sealed class FakeSettingsService : ISettingsService
    {
        public string CurrencyCode { get; set; } = "USD";

        public string AssignedBranchId { get; set; } = "branch-default";

        public string AssignedRegisterId { get; set; } = "register-default";

        public Task<AppSetting?> GetAsync(string scope, string? scopeId, string key, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<AppSetting?>(null);
        }

        public Task SetAsync(AppSetting setting, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<string> GetCurrencyCodeAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(CurrencyCode);
        }

        public Task<TaxRule?> GetDefaultTaxRuleAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<TaxRule?>(null);
        }

        public Task<string?> GetReceiptHeaderAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<string?>(null);
        }

        public Task<string?> GetReceiptFooterAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult<string?>(null);
        }

        public Task<string> GetAssignedBranchIdAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(AssignedBranchId);
        }

        public Task<string> GetAssignedRegisterIdAsync(CancellationToken cancellationToken = default)
        {
            return Task.FromResult(AssignedRegisterId);
        }
    }

    private sealed class FakeReportExportService : IReportExportService
    {
        public DailyReportExportRequest? LastRequest { get; private set; }

        public ReportExportResult NextResult { get; set; } = new(
            filePath: @"C:\exports\report.csv",
            fileName: "report.csv",
            sizeBytes: 128,
            exportedAtUtc: DateTime.UtcNow);

        public Exception? ExportException { get; set; }

        public Task<ReportExportResult> ExportDailySummaryCsvAsync(
            DailyReportExportRequest request,
            CancellationToken cancellationToken = default)
        {
            LastRequest = request;

            if (ExportException is not null)
            {
                throw ExportException;
            }

            return Task.FromResult(NextResult);
        }
    }

    private sealed class FakeInventoryService : IInventoryService
    {
        public IReadOnlyList<LowStockItemSnapshot> LowStockItems { get; set; } = Array.Empty<LowStockItemSnapshot>();

        public Exception? LowStockException { get; set; }

        public int GetLowStockCallCount { get; private set; }

        public Task RecordMovementAsync(InventoryMovement movement, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }

        public Task<int> GetOnHandAsync(
            string branchId,
            string productId,
            string? productVariantId = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(0);
        }

        public Task<IReadOnlyList<InventoryMovement>> GetMovementsAsync(
            string branchId,
            DateTime fromUtc,
            DateTime toUtc,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult<IReadOnlyList<InventoryMovement>>(Array.Empty<InventoryMovement>());
        }

        public Task<IReadOnlyList<LowStockItemSnapshot>> GetLowStockAsync(
            string branchId,
            int maxResults = 100,
            CancellationToken cancellationToken = default)
        {
            GetLowStockCallCount++;

            if (LowStockException is not null)
            {
                throw LowStockException;
            }

            return Task.FromResult(LowStockItems);
        }
    }

    private sealed class FakeAuthService : IAuthService
    {
        private readonly AuthSession? _session;

        public Func<CancellationToken, Task<AuthSession?>>? GetCurrentSessionHandler { get; set; }

        public int GetCurrentSessionCallCount { get; private set; }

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
            GetCurrentSessionCallCount++;

            if (GetCurrentSessionHandler is not null)
            {
                return GetCurrentSessionHandler(cancellationToken);
            }

            return Task.FromResult(_session);
        }

        public bool IsAuthorizedFor(RoleType requiredRole, RoleType actualRole)
        {
            if (requiredRole == RoleType.Manager)
            {
                return actualRole == RoleType.Manager;
            }

            return true;
        }
    }

    private sealed class FakeSalesService : ISalesService
    {
        public int VoidCallCount { get; private set; }

        public string? LastVoidSaleId { get; private set; }

        public string? LastVoidManagerUserId { get; private set; }

        public DateTime? LastVoidCurrentUtc { get; private set; }

        public int MarkRefundedCallCount { get; private set; }

        public string? LastMarkedRefundSaleId { get; private set; }

        public string? LastMarkedRefundManagerUserId { get; private set; }

        public bool LastMarkedRefundIsFullyRefunded { get; private set; }

        public Exception? VoidException { get; set; }

        public Exception? MarkRefundedException { get; set; }

        public Task<Sale> CreateDraftAsync(
            string branchId,
            string registerId,
            string cashierUserId,
            string currencyCode,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("Sales operations are not required for this test.");
        }

        public Task<CheckoutResult> FinalizeAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("Sales operations are not required for this test.");
        }

        public Task<Sale?> GetByIdAsync(string saleId, CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("Sales operations are not required for this test.");
        }

        public Task VoidAsync(
            string saleId,
            string managerApprovalUserId,
            DateTime currentUtc,
            CancellationToken cancellationToken = default)
        {
            VoidCallCount++;
            LastVoidSaleId = saleId;
            LastVoidManagerUserId = managerApprovalUserId;
            LastVoidCurrentUtc = currentUtc;

            if (VoidException is not null)
            {
                throw VoidException;
            }

            return Task.CompletedTask;
        }

        public Task MarkRefundedAsync(
            string saleId,
            bool isFullyRefunded,
            string managerApprovalUserId,
            CancellationToken cancellationToken = default)
        {
            MarkRefundedCallCount++;
            LastMarkedRefundSaleId = saleId;
            LastMarkedRefundManagerUserId = managerApprovalUserId;
            LastMarkedRefundIsFullyRefunded = isFullyRefunded;

            if (MarkRefundedException is not null)
            {
                throw MarkRefundedException;
            }

            return Task.CompletedTask;
        }
    }
}
