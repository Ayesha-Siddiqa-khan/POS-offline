// -----------------------------------------------------------------------------
// File: Infrastructure/DatabaseForeignKeyBehaviorTests.cs
// Purpose: Verifies SQLite foreign-key behaviors (restrict, cascade, set-null).
// Scope: Step 57 referential-integrity runtime coverage.
// -----------------------------------------------------------------------------

using System.Globalization;
using SQLite;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Integration-style tests for foreign-key runtime behavior.
/// </summary>
public sealed class DatabaseForeignKeyBehaviorTests
{
    /// <summary>
    /// Verifies inserting a register with a missing branch fails FK enforcement.
    /// </summary>
    [Fact]
    public async Task InsertRegister_WithMissingBranch_ShouldFailForeignKeyConstraint()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();
        string now = UtcNowText();

        SQLiteException exception = await Assert.ThrowsAsync<SQLiteException>(() =>
            connection.ExecuteAsync(
                @"INSERT INTO registers (id, branch_id, name, device_identifier, is_active, created_at_utc, updated_at_utc)
                  VALUES (?, ?, ?, ?, ?, ?, ?);",
                Guid.NewGuid().ToString("N"),
                "branch-missing",
                "Register FK Test",
                null,
                1,
                now,
                now));

        Assert.Contains("FOREIGN KEY constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies deleting a referenced branch is blocked by RESTRICT behavior.
    /// </summary>
    [Fact]
    public async Task DeleteBranch_WithDependentRegister_ShouldFailRestrictConstraint()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();

        // register-default references branch-default from seed defaults.
        SQLiteException exception = await Assert.ThrowsAsync<SQLiteException>(() =>
            connection.ExecuteAsync("DELETE FROM branches WHERE id = 'branch-default';"));

        Assert.Contains("FOREIGN KEY constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies deleting a customer sets sales.customer_id to NULL (ON DELETE SET NULL).
    /// </summary>
    [Fact]
    public async Task DeleteCustomer_WithReferencedSale_ShouldSetCustomerIdNull()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();
        string now = UtcNowText();
        string customerId = Guid.NewGuid().ToString("N");

        await connection.ExecuteAsync(
            @"INSERT INTO customers (id, display_name, phone, email, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?);",
            customerId,
            "Customer FK Test",
            null,
            null,
            now,
            now);

        string saleId = await InsertCompletedSaleAsync(connection, customerId, now);

        await connection.ExecuteAsync("DELETE FROM customers WHERE id = ?;", customerId);

        string? persistedCustomerId = await connection.ExecuteScalarAsync<string?>(
            "SELECT customer_id FROM sales WHERE id = ?;",
            saleId);

        Assert.Null(persistedCustomerId);
    }

    /// <summary>
    /// Verifies deleting a sale cascades into sale_lines and payments rows.
    /// </summary>
    [Fact]
    public async Task DeleteSale_ShouldCascadeToSaleLinesAndPayments()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        SQLiteAsyncConnection connection = await database.GetConnectionAsync();
        string now = UtcNowText();

        string saleId = await InsertCompletedSaleAsync(connection, customerId: null, now);

        await connection.ExecuteAsync(
            @"INSERT INTO sale_lines (
                  id, sale_id, line_number, product_id, product_variant_id, quantity, unit_price_minor, tax_code, tax_rate_basis_points,
                  is_tax_inclusive, line_subtotal_minor, tax_amount_minor, line_total_minor, currency_code, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
            Guid.NewGuid().ToString("N"),
            saleId,
            1,
            "product-demo-cola",
            null,
            1,
            199,
            "VAT",
            500,
            0,
            199,
            10,
            209,
            "USD",
            now,
            now);

        await connection.ExecuteAsync(
            @"INSERT INTO payments (id, sale_id, method, amount_minor, currency_code, reference, paid_at_utc, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);",
            Guid.NewGuid().ToString("N"),
            saleId,
            1,
            209,
            "USD",
            null,
            now,
            now,
            now);

        await connection.ExecuteAsync("DELETE FROM sales WHERE id = ?;", saleId);

        int saleLineCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM sale_lines WHERE sale_id = ?;", saleId);
        int paymentCount = await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM payments WHERE sale_id = ?;", saleId);

        Assert.Equal(0, saleLineCount);
        Assert.Equal(0, paymentCount);
    }

    private static async Task<string> InsertCompletedSaleAsync(
        SQLiteAsyncConnection connection,
        string? customerId,
        string nowUtc)
    {
        string saleId = Guid.NewGuid().ToString("N");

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
            customerId,
            null,
            null,
            "USD",
            2,
            100,
            5,
            105,
            105,
            nowUtc,
            null,
            nowUtc,
            nowUtc);

        return saleId;
    }

    private static string UtcNowText()
    {
        return DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
    }
}
