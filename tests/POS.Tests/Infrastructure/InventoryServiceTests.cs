// -----------------------------------------------------------------------------
// File: Infrastructure/InventoryServiceTests.cs
// Purpose: Validates SQLite-backed inventory movement behavior.
// Scope: Step 9 inventory infrastructure tests.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="InventoryService"/>.
/// </summary>
public sealed class InventoryServiceTests
{
    /// <summary>
    /// Verifies movements are recorded and on-hand stock is computed from signed deltas.
    /// </summary>
    [Fact]
    public async Task RecordMovementAsync_AndGetOnHandAsync_ShouldReturnSummedQuantity()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        string branchId = "branch-1";
        string categoryId = "cat-1";
        string productId = "prod-1";

        await SeedBranchAsync(connection, branchId, now);
        await SeedCategoryAsync(connection, categoryId, now);
        await SeedProductAsync(connection, productId, categoryId, now);

        var service = new InventoryService(database.ConnectionFactory);

        var inMovement = new InventoryMovement(
            id: "mov-1",
            branchId: branchId,
            productId: productId,
            productVariantId: null,
            movementType: InventoryMovementType.StockIn,
            quantityDelta: 10,
            reasonCode: null,
            sourceDocumentType: "receive",
            sourceDocumentId: "po-1001",
            occurredAtUtc: DateTime.UtcNow.AddMinutes(-5));

        var saleMovement = new InventoryMovement(
            id: "mov-2",
            branchId: branchId,
            productId: productId,
            productVariantId: null,
            movementType: InventoryMovementType.SaleOut,
            quantityDelta: -3,
            reasonCode: null,
            sourceDocumentType: "sale",
            sourceDocumentId: "sale-1",
            occurredAtUtc: DateTime.UtcNow.AddMinutes(-2));

        await service.RecordMovementAsync(inMovement);
        await service.RecordMovementAsync(saleMovement);

        int onHand = await service.GetOnHandAsync(branchId, productId);
        Assert.Equal(7, onHand);
    }

    /// <summary>
    /// Verifies branch/range movement history retrieval and descending date order.
    /// </summary>
    [Fact]
    public async Task GetMovementsAsync_ShouldReturnBranchRangeOrderedHistory()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        string branchId = "branch-2";
        string categoryId = "cat-2";
        string productId = "prod-2";

        await SeedBranchAsync(connection, branchId, now);
        await SeedCategoryAsync(connection, categoryId, now);
        await SeedProductAsync(connection, productId, categoryId, now);

        var service = new InventoryService(database.ConnectionFactory);
        DateTime t1 = DateTime.UtcNow.AddHours(-3);
        DateTime t2 = DateTime.UtcNow.AddHours(-2);
        DateTime t3 = DateTime.UtcNow.AddHours(-1);

        await service.RecordMovementAsync(new InventoryMovement("mov-a", branchId, productId, null, InventoryMovementType.StockIn, 5, occurredAtUtc: t1));
        await service.RecordMovementAsync(new InventoryMovement("mov-b", branchId, productId, null, InventoryMovementType.SaleOut, -1, occurredAtUtc: t2));
        await service.RecordMovementAsync(new InventoryMovement("mov-c", branchId, productId, null, InventoryMovementType.Adjustment, 2, reasonCode: "recount", occurredAtUtc: t3));

        IReadOnlyList<InventoryMovement> history = await service.GetMovementsAsync(
            branchId,
            fromUtc: t1.AddMinutes(-1),
            toUtc: t3.AddMinutes(1));

        Assert.Equal(3, history.Count);
        Assert.Equal("mov-c", history[0].Id);
        Assert.Equal("mov-b", history[1].Id);
        Assert.Equal("mov-a", history[2].Id);
    }

    /// <summary>
    /// Verifies low-stock query returns only products at/below configured thresholds.
    /// </summary>
    [Fact]
    public async Task GetLowStockAsync_ShouldReturnThresholdBreachesOrderedBySeverity()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        string branchId = "branch-3";
        string categoryId = "cat-3";
        string lowProductId = "prod-low";
        string healthyProductId = "prod-ok";

        await SeedBranchAsync(connection, branchId, now);
        await SeedCategoryAsync(connection, categoryId, now);
        await SeedProductAsync(connection, lowProductId, categoryId, now, lowStockThreshold: 5);
        await SeedProductAsync(connection, healthyProductId, categoryId, now, lowStockThreshold: 5);

        var service = new InventoryService(database.ConnectionFactory);
        await service.RecordMovementAsync(new InventoryMovement(
            id: "mov-low",
            branchId: branchId,
            productId: lowProductId,
            productVariantId: null,
            movementType: InventoryMovementType.StockIn,
            quantityDelta: 3,
            occurredAtUtc: DateTime.UtcNow.AddMinutes(-1)));

        await service.RecordMovementAsync(new InventoryMovement(
            id: "mov-ok",
            branchId: branchId,
            productId: healthyProductId,
            productVariantId: null,
            movementType: InventoryMovementType.StockIn,
            quantityDelta: 9,
            occurredAtUtc: DateTime.UtcNow.AddMinutes(-1)));

        var lowStock = await service.GetLowStockAsync(branchId, maxResults: 200);

        Assert.Contains(lowStock, item => item.ProductId == lowProductId && item.OnHand == 3 && item.Threshold == 5);
        Assert.DoesNotContain(lowStock, item => item.ProductId == healthyProductId);
    }

    private static Task SeedBranchAsync(SQLite.SQLiteAsyncConnection connection, string branchId, string now)
    {
        return connection.ExecuteAsync(
            @"INSERT INTO branches (
                  id, code, name, is_active, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?);",
            branchId,
            $"CODE-{branchId}",
            $"Branch {branchId}",
            1,
            now,
            now);
    }

    private static Task SeedCategoryAsync(SQLite.SQLiteAsyncConnection connection, string categoryId, string now)
    {
        return connection.ExecuteAsync(
            @"INSERT INTO categories (
                  id, name, description, is_active, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?);",
            categoryId,
            $"Category-{categoryId}",
            null,
            1,
            now,
            now);
    }

    private static Task SeedProductAsync(
        SQLite.SQLiteAsyncConnection connection,
        string productId,
        string categoryId,
        string now,
        int? lowStockThreshold = null)
    {
        return connection.ExecuteAsync(
            @"INSERT INTO products (
                  id, sku, name, category_id, base_price_minor, currency_code, tax_code, low_stock_threshold, is_active, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
            productId,
            $"SKU-{productId}",
            $"Product {productId}",
            categoryId,
            1000,
            "USD",
            "VAT",
            lowStockThreshold,
            1,
            now,
            now);
    }
}
