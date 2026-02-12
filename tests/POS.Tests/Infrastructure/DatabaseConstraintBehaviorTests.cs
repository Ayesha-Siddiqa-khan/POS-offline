// -----------------------------------------------------------------------------
// File: Infrastructure/DatabaseConstraintBehaviorTests.cs
// Purpose: Verifies critical SQLite unique/check constraints at runtime.
// Scope: Step 54 persistence integrity behavior coverage.
// -----------------------------------------------------------------------------

using System.Globalization;
using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Integration-style tests for database constraint behavior.
/// </summary>
public sealed class DatabaseConstraintBehaviorTests
{
    /// <summary>
    /// Verifies duplicate product SKU writes are rejected by the unique index.
    /// </summary>
    [Fact]
    public async Task InsertProduct_WithDuplicateSku_ShouldFailUniqueConstraint()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        string now = UtcNowText();
        string categoryId = Guid.NewGuid().ToString("N");
        string duplicateSku = "SKU-DUP-001";

        await connection.ExecuteAsync(
            @"INSERT INTO categories (id, name, description, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?);",
            categoryId,
            "Constraint Test Category",
            null,
            1,
            now,
            now);

        await connection.ExecuteAsync(
            @"INSERT INTO products (
                  id, sku, name, category_id, base_price_minor, currency_code, tax_code, low_stock_threshold, is_active, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
            Guid.NewGuid().ToString("N"),
            duplicateSku,
            "First Product",
            categoryId,
            100,
            "USD",
            "VAT",
            0,
            1,
            now,
            now);

        SQLiteException exception = await Assert.ThrowsAsync<SQLiteException>(() =>
            connection.ExecuteAsync(
                @"INSERT INTO products (
                      id, sku, name, category_id, base_price_minor, currency_code, tax_code, low_stock_threshold, is_active, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                Guid.NewGuid().ToString("N"),
                duplicateSku,
                "Second Product",
                categoryId,
                200,
                "USD",
                "VAT",
                0,
                1,
                now,
                now));

        Assert.Contains("UNIQUE constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("products.sku", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies manual-card payments require a non-null reference per schema CHECK constraint.
    /// </summary>
    [Fact]
    public async Task InsertPayment_ManualCardWithoutReference_ShouldFailCheckConstraint()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        string saleId = Guid.NewGuid().ToString("N");
        string now = UtcNowText();

        await connection.ExecuteAsync(
            @"INSERT INTO sales (
                  id, branch_id, register_id, cashier_user_id, customer_id, source_sale_id, manager_approval_user_id,
                  currency_code, status, subtotal_minor, tax_total_minor, total_minor, paid_total_minor,
                  completed_at_utc, voided_at_utc, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
            saleId,
            "branch-default",
            "register-default",
            "user-demo-cashier",
            null,
            null,
            null,
            "USD",
            2,
            1000,
            50,
            1050,
            1050,
            now,
            null,
            now,
            now);

        SQLiteException exception = await Assert.ThrowsAsync<SQLiteException>(() =>
            connection.ExecuteAsync(
                @"INSERT INTO payments (
                      id, sale_id, method, amount_minor, currency_code, reference, paid_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);",
                Guid.NewGuid().ToString("N"),
                saleId,
                2,
                1050,
                "USD",
                null,
                now,
                now,
                now));

        Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies duplicate barcode values are rejected globally.
    /// </summary>
    [Fact]
    public async Task InsertProductBarcode_WithDuplicateBarcode_ShouldFailUniqueConstraint()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();
        string now = UtcNowText();

        // Seed migration inserts 8901000000010 on product-demo-cola.
        SQLiteException exception = await Assert.ThrowsAsync<SQLiteException>(() =>
            connection.ExecuteAsync(
                @"INSERT INTO product_barcodes (id, product_id, product_variant_id, barcode, is_primary, created_at_utc)
                  VALUES (?, ?, ?, ?, ?, ?);",
                Guid.NewGuid().ToString("N"),
                "product-demo-cola",
                null,
                "8901000000010",
                0,
                now));

        Assert.Contains("UNIQUE constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("product_barcodes.barcode", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies non-null register device identifiers are unique across registers.
    /// </summary>
    [Fact]
    public async Task InsertRegister_WithDuplicateDeviceIdentifier_ShouldFailUniqueConstraint()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();
        string now = UtcNowText();
        string sharedDeviceIdentifier = "device-constraint-test-01";

        await connection.ExecuteAsync(
            @"INSERT INTO registers (id, branch_id, name, device_identifier, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?, ?);",
            Guid.NewGuid().ToString("N"),
            "branch-default",
            "Register A",
            sharedDeviceIdentifier,
            1,
            now,
            now);

        SQLiteException exception = await Assert.ThrowsAsync<SQLiteException>(() =>
            connection.ExecuteAsync(
                @"INSERT INTO registers (id, branch_id, name, device_identifier, is_active, created_at_utc, updated_at_utc)
                  VALUES (?, ?, ?, ?, ?, ?, ?);",
                Guid.NewGuid().ToString("N"),
                "branch-default",
                "Register B",
                sharedDeviceIdentifier,
                1,
                now,
                now));

        Assert.Contains("UNIQUE constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("registers.device_identifier", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static string UtcNowText()
    {
        return DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
    }
}
