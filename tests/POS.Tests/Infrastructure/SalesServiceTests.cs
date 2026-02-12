// -----------------------------------------------------------------------------
// File: Infrastructure/SalesServiceTests.cs
// Purpose: Validates SQLite-backed sales lifecycle behavior.
// Scope: Step 10 sales infrastructure tests.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Application.DTOs;
using POS.Domain.Enums;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="SalesService"/>.
/// </summary>
public sealed class SalesServiceTests
{
    /// <summary>
    /// Verifies checkout finalization persists sale, lines, and payments.
    /// </summary>
    [Fact]
    public async Task FinalizeAsync_ShouldPersistAndReturnCheckoutResult()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        await SeedBranchRegisterUserAndCatalogAsync(connection, now);
        var service = new SalesService(database.ConnectionFactory);

        var request = new CheckoutRequest(
            branchId: "branch-1",
            registerId: "register-1",
            cashierUserId: "user-cashier-1",
            currencyCode: "USD",
            lines:
            [
                new CheckoutLineRequest("product-1", null, 2, 500, "VAT", 500, isTaxInclusive: false)
            ],
            payments:
            [
                new CheckoutPaymentRequest(PaymentMethod.Cash, 1100)
            ],
            customerId: null,
            requestedAtUtc: DateTime.UtcNow);

        CheckoutResult result = await service.FinalizeAsync(request);
        Assert.Equal(SaleStatus.Completed, result.Status);
        Assert.Equal(1000, result.SubtotalMinor);
        Assert.Equal(50, result.TaxMinor);
        Assert.Equal(1050, result.TotalMinor);
        Assert.Equal(1100, result.PaidMinor);
        Assert.Equal(50, result.ChangeDueMinor);
        Assert.Single(result.PaymentIds);

        var persisted = await service.GetByIdAsync(result.SaleId);
        Assert.NotNull(persisted);
        Assert.Equal(SaleStatus.Completed, persisted!.Status);
        Assert.Single(persisted.Lines);
        Assert.Single(persisted.Payments);
    }

    /// <summary>
    /// Verifies same-day void updates persisted sale status.
    /// </summary>
    [Fact]
    public async Task VoidAsync_SameDayCompletedSale_ShouldMarkAsVoided()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        await SeedBranchRegisterUserAndCatalogAsync(connection, now);
        var service = new SalesService(database.ConnectionFactory);

        var request = new CheckoutRequest(
            branchId: "branch-1",
            registerId: "register-1",
            cashierUserId: "user-cashier-1",
            currencyCode: "USD",
            lines:
            [
                new CheckoutLineRequest("product-1", null, 1, 500, "VAT", 500, isTaxInclusive: false)
            ],
            payments:
            [
                new CheckoutPaymentRequest(PaymentMethod.Cash, 600)
            ],
            requestedAtUtc: DateTime.UtcNow);

        CheckoutResult result = await service.FinalizeAsync(request);
        await service.VoidAsync(result.SaleId, DateTime.UtcNow);

        var persisted = await service.GetByIdAsync(result.SaleId);
        Assert.NotNull(persisted);
        Assert.Equal(SaleStatus.Voided, persisted!.Status);
        Assert.NotNull(persisted.VoidedAtUtc);
    }

    private static async Task SeedBranchRegisterUserAndCatalogAsync(SQLite.SQLiteAsyncConnection connection, string now)
    {
        await connection.ExecuteAsync(
            @"INSERT INTO branches (id, code, name, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?);",
            "branch-1",
            "B1",
            "Branch 1",
            1,
            now,
            now);

        await connection.ExecuteAsync(
            @"INSERT INTO registers (id, branch_id, name, device_identifier, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?, ?);",
            "register-1",
            "branch-1",
            "Register 1",
            "device-1",
            1,
            now,
            now);

        await connection.ExecuteAsync(
            @"INSERT INTO users (id, username, display_name, password_hash, role, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?, ?, ?);",
            "user-cashier-1",
            "cashier1",
            "Cashier 1",
            "sha256:test",
            1,
            1,
            now,
            now);

        await connection.ExecuteAsync(
            @"INSERT INTO categories (id, name, description, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?);",
            "category-1",
            "Category 1",
            null,
            1,
            now,
            now);

        await connection.ExecuteAsync(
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
    }
}
