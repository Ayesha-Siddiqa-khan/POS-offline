// -----------------------------------------------------------------------------
// File: Application/ReportDtoContractsTests.cs
// Purpose: Verifies report DTO validation and normalization rules.
// Scope: Step 31 application DTO test coverage for reporting contracts.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;
using POS.Application.DTOs;
using POS.Domain.ValueObjects;
using Xunit;

namespace POS.Tests.Application;

/// <summary>
/// Tests for reporting DTO constructor contracts.
/// </summary>
public sealed class ReportDtoContractsTests
{
    /// <summary>
    /// Verifies report filter normalizes local timestamps to UTC and trims optional text fields.
    /// </summary>
    [Fact]
    public void ReportFilter_WhenValid_ShouldNormalizeFields()
    {
        DateTime fromLocal = new DateTime(2026, 2, 10, 8, 0, 0, DateTimeKind.Local);
        DateTime toLocal = new DateTime(2026, 2, 10, 18, 0, 0, DateTimeKind.Local);

        var filter = new ReportFilter(
            fromUtc: fromLocal,
            toUtc: toLocal,
            branchId: " branch-1 ",
            registerId: " register-1 ",
            includeVoidedSales: false,
            includeRefundedSales: true,
            searchText: "  milk  ");

        Assert.Equal(fromLocal.ToUniversalTime(), filter.FromUtc);
        Assert.Equal(toLocal.ToUniversalTime(), filter.ToUtc);
        Assert.Equal("branch-1", filter.BranchId);
        Assert.Equal("register-1", filter.RegisterId);
        Assert.False(filter.IncludeVoidedSales);
        Assert.True(filter.IncludeRefundedSales);
        Assert.Equal("milk", filter.SearchText);
    }

    /// <summary>
    /// Verifies report filter rejects ranges where end is before start.
    /// </summary>
    [Fact]
    public void ReportFilter_WhenEndBeforeStart_ShouldThrowArgumentException()
    {
        DateTime fromUtc = new DateTime(2026, 2, 10, 10, 0, 0, DateTimeKind.Utc);
        DateTime toUtc = new DateTime(2026, 2, 10, 9, 59, 59, DateTimeKind.Utc);

        Assert.Throws<ArgumentException>(() => new ReportFilter(fromUtc, toUtc));
    }

    /// <summary>
    /// Verifies report filter rejects unspecified timestamp kinds.
    /// </summary>
    [Fact]
    public void ReportFilter_WhenTimestampKindIsUnspecified_ShouldThrowArgumentOutOfRangeException()
    {
        DateTime from = new DateTime(2026, 2, 10, 8, 0, 0, DateTimeKind.Unspecified);
        DateTime to = new DateTime(2026, 2, 10, 18, 0, 0, DateTimeKind.Utc);

        Assert.Throws<ArgumentOutOfRangeException>(() => new ReportFilter(from, to));
    }

    /// <summary>
    /// Verifies daily export request normalizes date/currency and defaults low-stock rows.
    /// </summary>
    [Fact]
    public void DailyReportExportRequest_WhenValid_ShouldNormalizeAndDefaultCollections()
    {
        DateTime reportDateLocal = new DateTime(2026, 2, 11, 14, 30, 0, DateTimeKind.Local);
        var filter = new ReportFilter(
            fromUtc: new DateTime(2026, 2, 11, 0, 0, 0, DateTimeKind.Utc),
            toUtc: new DateTime(2026, 2, 11, 23, 59, 59, DateTimeKind.Utc),
            branchId: null,
            registerId: null,
            includeVoidedSales: true,
            includeRefundedSales: true,
            searchText: null);

        var salesSummary = new SalesReportSnapshot(
            GrossSales: new Money(10_000, "USD"),
            TaxTotal: new Money(500, "USD"),
            NetSales: new Money(9_500, "USD"),
            CompletedSaleCount: 12,
            VoidedSaleCount: 1,
            RefundedSaleCount: 0,
            CashPaymentTotal: new Money(6_000, "USD"),
            ManualCardPaymentTotal: new Money(4_000, "USD"),
            CashPaymentCount: 8,
            ManualCardPaymentCount: 4);

        var inventorySummary = new InventoryReportSnapshot(
            DistinctProductCount: 5,
            TotalMovementCount: 14,
            NetQuantityDelta: -3);

        var request = new DailyReportExportRequest(
            reportDateLocal: reportDateLocal,
            filter: filter,
            currencyCode: " usd ",
            salesSummary: salesSummary,
            inventorySummary: inventorySummary,
            lowStockItems: null);

        Assert.Equal(reportDateLocal.Date, request.ReportDateLocal);
        Assert.Equal("USD", request.CurrencyCode);
        Assert.Same(filter, request.Filter);
        Assert.Same(salesSummary, request.SalesSummary);
        Assert.Same(inventorySummary, request.InventorySummary);
        Assert.NotNull(request.LowStockItems);
        Assert.Empty(request.LowStockItems);
    }

    /// <summary>
    /// Verifies daily export request rejects invalid currency inputs.
    /// </summary>
    [Fact]
    public void DailyReportExportRequest_WhenCurrencyInvalid_ShouldThrowArgumentException()
    {
        var filter = new ReportFilter(
            fromUtc: new DateTime(2026, 2, 11, 0, 0, 0, DateTimeKind.Utc),
            toUtc: new DateTime(2026, 2, 11, 23, 59, 59, DateTimeKind.Utc));

        var salesSummary = new SalesReportSnapshot(
            GrossSales: new Money(0, "USD"),
            TaxTotal: new Money(0, "USD"),
            NetSales: new Money(0, "USD"),
            CompletedSaleCount: 0,
            VoidedSaleCount: 0,
            RefundedSaleCount: 0,
            CashPaymentTotal: new Money(0, "USD"),
            ManualCardPaymentTotal: new Money(0, "USD"),
            CashPaymentCount: 0,
            ManualCardPaymentCount: 0);

        var inventorySummary = new InventoryReportSnapshot(0, 0, 0);

        Assert.Throws<ArgumentException>(() => new DailyReportExportRequest(
            reportDateLocal: DateTime.Today,
            filter: filter,
            currencyCode: "US",
            salesSummary: salesSummary,
            inventorySummary: inventorySummary,
            lowStockItems: Array.Empty<LowStockItemSnapshot>()));
    }

    /// <summary>
    /// Verifies export result trims strings and normalizes timestamps to UTC.
    /// </summary>
    [Fact]
    public void ReportExportResult_WhenValid_ShouldNormalizeFields()
    {
        DateTime exportedAtLocal = new DateTime(2026, 2, 12, 9, 0, 0, DateTimeKind.Local);

        var result = new ReportExportResult(
            filePath: " C:\\exports\\daily_2026-02-12.csv ",
            fileName: " daily_2026-02-12.csv ",
            sizeBytes: 2048,
            exportedAtUtc: exportedAtLocal);

        Assert.Equal("C:\\exports\\daily_2026-02-12.csv", result.FilePath);
        Assert.Equal("daily_2026-02-12.csv", result.FileName);
        Assert.Equal(2048, result.SizeBytes);
        Assert.Equal(exportedAtLocal.ToUniversalTime(), result.ExportedAtUtc);
    }

    /// <summary>
    /// Verifies export result rejects invalid payload values.
    /// </summary>
    [Fact]
    public void ReportExportResult_WhenInvalid_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReportExportResult(
            filePath: "C:\\exports\\daily.csv",
            fileName: "daily.csv",
            sizeBytes: -1,
            exportedAtUtc: DateTime.UtcNow));

        Assert.Throws<ArgumentOutOfRangeException>(() => new ReportExportResult(
            filePath: "C:\\exports\\daily.csv",
            fileName: "daily.csv",
            sizeBytes: 1,
            exportedAtUtc: new DateTime(2026, 2, 12, 9, 0, 0, DateTimeKind.Unspecified)));
    }
}
