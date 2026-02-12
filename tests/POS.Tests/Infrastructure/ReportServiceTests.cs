// -----------------------------------------------------------------------------
// File: Infrastructure/ReportServiceTests.cs
// Purpose: Validates SQLite-backed sales and inventory summary reporting.
// Scope: Step 11 reporting infrastructure tests.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Application.DTOs;
using POS.Domain.Enums;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="ReportService"/>.
/// </summary>
public sealed class ReportServiceTests
{
    /// <summary>
    /// Verifies sales summary totals and status counts with filter flags applied.
    /// </summary>
    [Fact]
    public async Task GetSalesSummaryAsync_ShouldApplyStatusFiltersAndAggregateTotals()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        DateTime from = DateTime.UtcNow.AddDays(-1);
        DateTime to = DateTime.UtcNow.AddDays(1);

        await SeedBranchAndRegisterAsync(connection, now);
        await SeedSalesAsync(connection, now);

        var service = new ReportService(database.ConnectionFactory);
        var filter = new ReportFilter(
            fromUtc: from,
            toUtc: to,
            branchId: "branch-1",
            registerId: "register-1",
            includeVoidedSales: false,
            includeRefundedSales: false);

        var summary = await service.GetSalesSummaryAsync(filter, "USD");

        Assert.Equal(1000, summary.GrossSales.MinorAmount);
        Assert.Equal(50, summary.TaxTotal.MinorAmount);
        Assert.Equal(950, summary.NetSales.MinorAmount);
        Assert.Equal(1, summary.CompletedSaleCount);
        Assert.Equal(0, summary.VoidedSaleCount);
        Assert.Equal(0, summary.RefundedSaleCount);
        Assert.Equal(1000, summary.CashPaymentTotal.MinorAmount);
        Assert.Equal(0, summary.ManualCardPaymentTotal.MinorAmount);
        Assert.Equal(1, summary.CashPaymentCount);
        Assert.Equal(0, summary.ManualCardPaymentCount);
    }

    /// <summary>
    /// Verifies payment totals/counts include all statuses when filters include voided and refunded sales.
    /// </summary>
    [Fact]
    public async Task GetSalesSummaryAsync_WithVoidedAndRefundedIncluded_ShouldAggregatePaymentBreakdown()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        DateTime from = DateTime.UtcNow.AddDays(-1);
        DateTime to = DateTime.UtcNow.AddDays(1);

        await SeedBranchAndRegisterAsync(connection, now);
        await SeedSalesAsync(connection, now);

        var service = new ReportService(database.ConnectionFactory);
        var filter = new ReportFilter(
            fromUtc: from,
            toUtc: to,
            branchId: "branch-1",
            registerId: "register-1",
            includeVoidedSales: true,
            includeRefundedSales: true);

        var summary = await service.GetSalesSummaryAsync(filter, "USD");

        Assert.Equal(1000, summary.CashPaymentTotal.MinorAmount);
        Assert.Equal(1300, summary.ManualCardPaymentTotal.MinorAmount);
        Assert.Equal(1, summary.CashPaymentCount);
        Assert.Equal(2, summary.ManualCardPaymentCount);
    }

    /// <summary>
    /// Verifies inventory summary aggregates movement count, net delta, and distinct products.
    /// </summary>
    [Fact]
    public async Task GetInventorySummaryAsync_ShouldAggregateMovementMetrics()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        DateTime from = DateTime.UtcNow.AddDays(-1);
        DateTime to = DateTime.UtcNow.AddDays(1);

        await SeedBranchAndRegisterAsync(connection, now);
        await SeedInventoryMovementsAsync(connection, now);

        var service = new ReportService(database.ConnectionFactory);
        var filter = new ReportFilter(
            fromUtc: from,
            toUtc: to,
            branchId: "branch-1");

        var summary = await service.GetInventorySummaryAsync(filter);

        Assert.Equal(2, summary.DistinctProductCount);
        Assert.Equal(3, summary.TotalMovementCount);
        Assert.Equal(6, summary.NetQuantityDelta);
    }

    /// <summary>
    /// Verifies sales report search text narrows results by sale ID and affects totals.
    /// </summary>
    [Fact]
    public async Task GetSalesSummaryAsync_WithSearchText_ShouldFilterBySaleIdentifier()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        DateTime from = DateTime.UtcNow.AddDays(-1);
        DateTime to = DateTime.UtcNow.AddDays(1);

        await SeedBranchAndRegisterAsync(connection, now);
        await SeedSalesAsync(connection, now);

        var service = new ReportService(database.ConnectionFactory);
        var filter = new ReportFilter(
            fromUtc: from,
            toUtc: to,
            branchId: "branch-1",
            registerId: "register-1",
            includeVoidedSales: true,
            includeRefundedSales: true,
            searchText: "sale-voided");

        var summary = await service.GetSalesSummaryAsync(filter, "USD");

        Assert.Equal(500, summary.GrossSales.MinorAmount);
        Assert.Equal(20, summary.TaxTotal.MinorAmount);
        Assert.Equal(480, summary.NetSales.MinorAmount);
        Assert.Equal(0, summary.CompletedSaleCount);
        Assert.Equal(1, summary.VoidedSaleCount);
        Assert.Equal(0, summary.RefundedSaleCount);
        Assert.Equal(0, summary.CashPaymentCount);
        Assert.Equal(1, summary.ManualCardPaymentCount);
    }

    /// <summary>
    /// Verifies sales report search text matches customer display names (case-insensitive).
    /// </summary>
    [Fact]
    public async Task GetSalesSummaryAsync_WithSearchText_ShouldFilterByCustomerDisplayName()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        DateTime from = DateTime.UtcNow.AddDays(-1);
        DateTime to = DateTime.UtcNow.AddDays(1);

        await SeedBranchAndRegisterAsync(connection, now);
        await SeedSalesAsync(connection, now);

        var service = new ReportService(database.ConnectionFactory);
        var filter = new ReportFilter(
            fromUtc: from,
            toUtc: to,
            branchId: "branch-1",
            registerId: "register-1",
            includeVoidedSales: true,
            includeRefundedSales: true,
            searchText: "alice");

        var summary = await service.GetSalesSummaryAsync(filter, "USD");

        Assert.Equal(800, summary.GrossSales.MinorAmount);
        Assert.Equal(40, summary.TaxTotal.MinorAmount);
        Assert.Equal(760, summary.NetSales.MinorAmount);
        Assert.Equal(0, summary.CompletedSaleCount);
        Assert.Equal(0, summary.VoidedSaleCount);
        Assert.Equal(1, summary.RefundedSaleCount);
        Assert.Equal(0, summary.CashPaymentCount);
        Assert.Equal(1, summary.ManualCardPaymentCount);
    }

    /// <summary>
    /// Verifies inventory report search text narrows results by product/source fields.
    /// </summary>
    [Fact]
    public async Task GetInventorySummaryAsync_WithSearchText_ShouldFilterMovements()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        DateTime from = DateTime.UtcNow.AddDays(-1);
        DateTime to = DateTime.UtcNow.AddDays(1);

        await SeedBranchAndRegisterAsync(connection, now);
        await SeedInventoryMovementsAsync(connection, now);

        var service = new ReportService(database.ConnectionFactory);
        var filter = new ReportFilter(
            fromUtc: from,
            toUtc: to,
            branchId: "branch-1",
            searchText: "doc-2");

        var summary = await service.GetInventorySummaryAsync(filter);

        Assert.Equal(1, summary.DistinctProductCount);
        Assert.Equal(1, summary.TotalMovementCount);
        Assert.Equal(-3, summary.NetQuantityDelta);
    }

    /// <summary>
    /// Verifies inventory report search supports product SKU and product name terms.
    /// </summary>
    [Fact]
    public async Task GetInventorySummaryAsync_WithSearchText_ShouldFilterByProductSkuAndName()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        DateTime from = DateTime.UtcNow.AddDays(-1);
        DateTime to = DateTime.UtcNow.AddDays(1);

        await SeedBranchAndRegisterAsync(connection, now);
        await SeedInventoryMovementsAsync(connection, now);

        var service = new ReportService(database.ConnectionFactory);
        var skuFilter = new ReportFilter(
            fromUtc: from,
            toUtc: to,
            branchId: "branch-1",
            searchText: "sku-2");

        var skuSummary = await service.GetInventorySummaryAsync(skuFilter);

        Assert.Equal(1, skuSummary.DistinctProductCount);
        Assert.Equal(1, skuSummary.TotalMovementCount);
        Assert.Equal(-1, skuSummary.NetQuantityDelta);

        var nameFilter = new ReportFilter(
            fromUtc: from,
            toUtc: to,
            branchId: "branch-1",
            searchText: "PrOdUcT 1");

        var nameSummary = await service.GetInventorySummaryAsync(nameFilter);

        Assert.Equal(1, nameSummary.DistinctProductCount);
        Assert.Equal(2, nameSummary.TotalMovementCount);
        Assert.Equal(7, nameSummary.NetQuantityDelta);
    }

    private static Task SeedBranchAndRegisterAsync(SQLite.SQLiteAsyncConnection connection, string now)
    {
        return connection.RunInTransactionAsync(db =>
        {
            db.Execute(
                @"INSERT INTO branches (id, code, name, is_active, created_at_utc, updated_at_utc)
                  VALUES (?, ?, ?, ?, ?, ?);",
                "branch-1",
                "B1",
                "Branch 1",
                1,
                now,
                now);

            db.Execute(
                @"INSERT INTO registers (id, branch_id, name, device_identifier, is_active, created_at_utc, updated_at_utc)
                  VALUES (?, ?, ?, ?, ?, ?, ?);",
                "register-1",
                "branch-1",
                "Register 1",
                "dev-1",
                1,
                now,
                now);

            db.Execute(
                @"INSERT INTO users (id, username, display_name, password_hash, role, is_active, created_at_utc, updated_at_utc)
                  VALUES (?, ?, ?, ?, ?, ?, ?, ?);",
                "cashier-1",
                "cashier1",
                "Cashier 1",
                "sha256:test",
                1,
                1,
                now,
                now);

            db.Execute(
                @"INSERT INTO categories (id, name, description, is_active, created_at_utc, updated_at_utc)
                  VALUES (?, ?, ?, ?, ?, ?);",
                "category-1",
                "Category 1",
                null,
                1,
                now,
                now);

            db.Execute(
                @"INSERT INTO products (id, sku, name, category_id, base_price_minor, currency_code, tax_code, low_stock_threshold, is_active, created_at_utc, updated_at_utc)
                  VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "product-1",
                "SKU-1",
                "Product 1",
                "category-1",
                500,
                "USD",
                "VAT",
                null,
                1,
                now,
                now);

            db.Execute(
                @"INSERT INTO products (id, sku, name, category_id, base_price_minor, currency_code, tax_code, low_stock_threshold, is_active, created_at_utc, updated_at_utc)
                  VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "product-2",
                "SKU-2",
                "Product 2",
                "category-1",
                700,
                "USD",
                "VAT",
                null,
                1,
                now,
                now);

            db.Execute(
                @"INSERT INTO customers (id, display_name, phone, email, created_at_utc, updated_at_utc)
                  VALUES (?, ?, ?, ?, ?, ?);",
                "customer-1",
                "Alice Johnson",
                null,
                null,
                now,
                now);
        });
    }

    private static Task SeedSalesAsync(SQLite.SQLiteAsyncConnection connection, string now)
    {
        return connection.RunInTransactionAsync(db =>
        {
            db.Execute(
                @"INSERT INTO sales (
                      id, branch_id, register_id, cashier_user_id, customer_id, source_sale_id, manager_approval_user_id,
                      currency_code, status, subtotal_minor, tax_total_minor, total_minor, paid_total_minor,
                      completed_at_utc, voided_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "sale-completed",
                "branch-1",
                "register-1",
                "cashier-1",
                null,
                null,
                null,
                "USD",
                2,
                950,
                50,
                1000,
                1000,
                now,
                null,
                now,
                now);

            db.Execute(
                @"INSERT INTO payments (
                      id, sale_id, method, amount_minor, currency_code, reference, paid_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "pay-completed",
                "sale-completed",
                (int)PaymentMethod.Cash,
                1000,
                "USD",
                null,
                now,
                now,
                now);

            db.Execute(
                @"INSERT INTO sales (
                      id, branch_id, register_id, cashier_user_id, customer_id, source_sale_id, manager_approval_user_id,
                      currency_code, status, subtotal_minor, tax_total_minor, total_minor, paid_total_minor,
                      completed_at_utc, voided_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "sale-voided",
                "branch-1",
                "register-1",
                "cashier-1",
                null,
                null,
                null,
                "USD",
                3,
                480,
                20,
                500,
                500,
                now,
                now,
                now,
                now);

            db.Execute(
                @"INSERT INTO payments (
                      id, sale_id, method, amount_minor, currency_code, reference, paid_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "pay-voided",
                "sale-voided",
                (int)PaymentMethod.ManualCard,
                500,
                "USD",
                "MC-VOID",
                now,
                now,
                now);

            db.Execute(
                @"INSERT INTO sales (
                      id, branch_id, register_id, cashier_user_id, customer_id, source_sale_id, manager_approval_user_id,
                      currency_code, status, subtotal_minor, tax_total_minor, total_minor, paid_total_minor,
                      completed_at_utc, voided_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "sale-refunded",
                "branch-1",
                "register-1",
                "cashier-1",
                "customer-1",
                null,
                null,
                "USD",
                4,
                760,
                40,
                800,
                800,
                now,
                null,
                now,
                now);

            db.Execute(
                @"INSERT INTO payments (
                      id, sale_id, method, amount_minor, currency_code, reference, paid_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "pay-refunded",
                "sale-refunded",
                (int)PaymentMethod.ManualCard,
                800,
                "USD",
                "MC-REF",
                now,
                now,
                now);
        });
    }

    private static Task SeedInventoryMovementsAsync(SQLite.SQLiteAsyncConnection connection, string now)
    {
        return connection.RunInTransactionAsync(db =>
        {
            db.Execute(
                @"INSERT INTO inventory_movements (
                      id, branch_id, product_id, product_variant_id, movement_type, quantity_delta, reason_code,
                      source_document_type, source_document_id, occurred_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "mov-1",
                "branch-1",
                "product-1",
                null,
                1,
                10,
                null,
                "stockin",
                "doc-1",
                now,
                now,
                now);

            db.Execute(
                @"INSERT INTO inventory_movements (
                      id, branch_id, product_id, product_variant_id, movement_type, quantity_delta, reason_code,
                      source_document_type, source_document_id, occurred_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "mov-2",
                "branch-1",
                "product-1",
                null,
                3,
                -3,
                null,
                "sale",
                "doc-2",
                now,
                now,
                now);

            db.Execute(
                @"INSERT INTO inventory_movements (
                      id, branch_id, product_id, product_variant_id, movement_type, quantity_delta, reason_code,
                      source_document_type, source_document_id, occurred_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                "mov-3",
                "branch-1",
                "product-2",
                null,
                5,
                -1,
                "shrink",
                "adjustment",
                "doc-3",
                now,
                now,
                now);
        });
    }
}
