// -----------------------------------------------------------------------------
// File: Infrastructure/ReportExportServiceTests.cs
// Purpose: Validates local CSV export behavior for report summaries.
// Scope: Step 16 reporting CSV export tests.
// -----------------------------------------------------------------------------

using POS.Application.DTOs;
using POS.Application.Abstractions;
using POS.Domain.ValueObjects;
using POS.Infrastructure.Data;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="ReportExportService"/>.
/// </summary>
public sealed class ReportExportServiceTests
{
    /// <summary>
    /// Verifies CSV export creates a file with expected summary rows.
    /// </summary>
    [Fact]
    public async Task ExportDailySummaryCsvAsync_ShouldCreateCsvFileWithSummaryRows()
    {
        string tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "pos-offline-report-export-tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);

        try
        {
            SqliteOptions options = new()
            {
                DatabasePath = Path.Combine(tempDirectory, "test.db3")
            };

            var service = new ReportExportService(options);
            var filter = new ReportFilter(
                fromUtc: DateTime.UtcNow.Date,
                toUtc: DateTime.UtcNow.Date.AddDays(1).AddTicks(-1),
                includeVoidedSales: true,
                includeRefundedSales: false);

            var request = new DailyReportExportRequest(
                reportDateLocal: DateTime.Today,
                filter: filter,
                currencyCode: "usd",
                salesSummary: new SalesReportSnapshot(
                    GrossSales: new Money(12_345, "USD"),
                    TaxTotal: new Money(1_234, "USD"),
                    NetSales: new Money(11_111, "USD"),
                    CompletedSaleCount: 15,
                    VoidedSaleCount: 1,
                    RefundedSaleCount: 2,
                    CashPaymentTotal: new Money(9_000, "USD"),
                    ManualCardPaymentTotal: new Money(3_345, "USD"),
                    CashPaymentCount: 12,
                    ManualCardPaymentCount: 3),
                inventorySummary: new InventoryReportSnapshot(
                    DistinctProductCount: 9,
                    TotalMovementCount: 32,
                    NetQuantityDelta: -4),
                lowStockItems:
                [
                    new LowStockItemSnapshot("prod-1", "SKU-1", "Milk", 2, 5)
                ]);

            ReportExportResult result = await service.ExportDailySummaryCsvAsync(request);

            Assert.True(File.Exists(result.FilePath));
            Assert.EndsWith(".csv", result.FileName, StringComparison.OrdinalIgnoreCase);
            Assert.True(result.SizeBytes > 0);

            string content = await File.ReadAllTextAsync(result.FilePath);
            Assert.Contains("Section,Metric,Value", content);
            Assert.Contains("Sales,Gross Sales,USD 123.45", content);
            Assert.Contains("Sales,Cash Payment Total,USD 90.00", content);
            Assert.Contains("Sales,Manual Card Payment Count,3", content);
            Assert.Contains("Inventory,Net Quantity Delta,-4", content);
            Assert.Contains("Inventory,Low Stock Item Count,1", content);
            Assert.Contains("LowStock,SKU-1 (prod-1),Name=Milk;OnHand=2;Threshold=5", content);
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, recursive: true);
            }
        }
    }

    /// <summary>
    /// Verifies values containing commas are quoted according to CSV rules.
    /// </summary>
    [Fact]
    public async Task ExportDailySummaryCsvAsync_WithSearchTextContainingComma_ShouldQuoteCsvValue()
    {
        string tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "pos-offline-report-export-tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);

        try
        {
            SqliteOptions options = new()
            {
                DatabasePath = Path.Combine(tempDirectory, "test.db3")
            };

            var service = new ReportExportService(options);
            var filter = new ReportFilter(
                fromUtc: DateTime.UtcNow.Date,
                toUtc: DateTime.UtcNow.Date.AddDays(1).AddTicks(-1),
                searchText: "milk,eggs");

            var request = new DailyReportExportRequest(
                reportDateLocal: DateTime.Today,
                filter: filter,
                currencyCode: "USD",
                salesSummary: new SalesReportSnapshot(
                    GrossSales: new Money(100, "USD"),
                    TaxTotal: new Money(0, "USD"),
                    NetSales: new Money(100, "USD"),
                    CompletedSaleCount: 1,
                    VoidedSaleCount: 0,
                    RefundedSaleCount: 0,
                    CashPaymentTotal: new Money(100, "USD"),
                    ManualCardPaymentTotal: new Money(0, "USD"),
                    CashPaymentCount: 1,
                    ManualCardPaymentCount: 0),
                inventorySummary: new InventoryReportSnapshot(
                    DistinctProductCount: 1,
                    TotalMovementCount: 1,
                    NetQuantityDelta: 1),
                lowStockItems:
                [
                    new LowStockItemSnapshot("prod-2", "SKU-2", "Eggs, Large", 1, 3)
                ]);

            ReportExportResult result = await service.ExportDailySummaryCsvAsync(request);
            string content = await File.ReadAllTextAsync(result.FilePath);

            Assert.Contains("Metadata,Search Text,\"milk,eggs\"", content);
            Assert.Contains("LowStock,SKU-2 (prod-2),\"Name=Eggs, Large;OnHand=1;Threshold=3\"", content);
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, recursive: true);
            }
        }
    }
}
