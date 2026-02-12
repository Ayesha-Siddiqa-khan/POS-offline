// -----------------------------------------------------------------------------
// File: Infrastructure/ProductServiceTests.cs
// Purpose: Validates SQLite-backed product lookup behavior.
// Scope: Step 8 product lookup infrastructure tests.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="ProductService"/>.
/// </summary>
public sealed class ProductServiceTests
{
    /// <summary>
    /// Verifies barcode lookup resolves product, variant, and effective override price.
    /// </summary>
    [Fact]
    public async Task FindByBarcodeAsync_ShouldReturnVariantAndEffectivePrice()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        string categoryId = "cat-1";
        string productId = "prod-1";
        string variantId = "var-1";
        string barcode = "1234567890123";

        await SeedCategoryAsync(connection, categoryId, now);
        await SeedProductAsync(connection, productId, categoryId, "SKU-BASE", "Milk", 1000, "USD", 1, now);
        await SeedVariantAsync(connection, variantId, productId, "SKU-VAR", 1200, "USD", 1, now);
        await SeedBarcodeAsync(connection, "bc-1", productId, variantId, barcode, now);

        var service = new ProductService(database.ConnectionFactory);
        var result = await service.FindByBarcodeAsync(barcode);

        Assert.NotNull(result);
        Assert.Equal(productId, result!.Product.Id);
        Assert.NotNull(result.Variant);
        Assert.Equal(variantId, result.Variant!.Id);
        Assert.Equal(1200, result.EffectiveUnitPrice.MinorAmount);
        Assert.Equal("USD", result.EffectiveUnitPrice.CurrencyCode);
        Assert.Equal(barcode, result.MatchedBarcode);
    }

    /// <summary>
    /// Verifies SKU lookup returns a product without requiring variant records.
    /// </summary>
    [Fact]
    public async Task FindBySkuAsync_WithProductSku_ShouldReturnProduct()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        string categoryId = "cat-2";
        string productId = "prod-2";
        string sku = "SKU-COFFEE";

        await SeedCategoryAsync(connection, categoryId, now);
        await SeedProductAsync(connection, productId, categoryId, sku, "Coffee", 1500, "USD", 1, now);

        var service = new ProductService(database.ConnectionFactory);
        var result = await service.FindBySkuAsync(sku);

        Assert.NotNull(result);
        Assert.Equal(productId, result!.Product.Id);
        Assert.Null(result.Variant);
        Assert.Equal(1500, result.EffectiveUnitPrice.MinorAmount);
    }

    /// <summary>
    /// Verifies search returns only active products and respects text matching.
    /// </summary>
    [Fact]
    public async Task SearchAsync_ShouldReturnOnlyActiveMatches()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        string categoryId = "cat-3";
        await SeedCategoryAsync(connection, categoryId, now);
        await SeedProductAsync(connection, "prod-a", categoryId, "SKU-COLA-A", "Cola A", 400, "USD", 1, now);
        await SeedProductAsync(connection, "prod-b", categoryId, "SKU-COLA-B", "Cola B", 450, "USD", 0, now);
        await SeedProductAsync(connection, "prod-c", categoryId, "SKU-WATER", "Water", 300, "USD", 1, now);

        var service = new ProductService(database.ConnectionFactory);
        var results = await service.SearchAsync("sku-cola-a", 10);

        Assert.Single(results);
        Assert.Equal("prod-a", results[0].Product.Id);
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
        string sku,
        string name,
        long basePriceMinor,
        string currencyCode,
        int isActive,
        string now)
    {
        return connection.ExecuteAsync(
            @"INSERT INTO products (
                  id, sku, name, category_id, base_price_minor, currency_code, tax_code, low_stock_threshold, is_active, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
            productId,
            sku,
            name,
            categoryId,
            basePriceMinor,
            currencyCode,
            "VAT",
            null,
            isActive,
            now,
            now);
    }

    private static Task SeedVariantAsync(
        SQLite.SQLiteAsyncConnection connection,
        string variantId,
        string productId,
        string sku,
        long? priceOverrideMinor,
        string? currencyCode,
        int isActive,
        string now)
    {
        return connection.ExecuteAsync(
            @"INSERT INTO product_variants (
                  id, product_id, sku, attribute1_name, attribute1_value, attribute2_name, attribute2_value,
                  price_override_minor, currency_code, is_active, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
            variantId,
            productId,
            sku,
            "Size",
            "L",
            null,
            null,
            priceOverrideMinor,
            currencyCode,
            isActive,
            now,
            now);
    }

    private static Task SeedBarcodeAsync(
        SQLite.SQLiteAsyncConnection connection,
        string barcodeId,
        string productId,
        string? variantId,
        string barcode,
        string now)
    {
        return connection.ExecuteAsync(
            @"INSERT INTO product_barcodes (
                  id, product_id, product_variant_id, barcode, is_primary, created_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?);",
            barcodeId,
            productId,
            variantId,
            barcode,
            1,
            now);
    }
}
