// -----------------------------------------------------------------------------
// File: Infrastructure/SalesServiceTests.cs
// Purpose: Validates SQLite-backed sales lifecycle behavior.
// Scope: Step 10 sales infrastructure tests.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Application.DTOs;
using POS.Domain.Enums;
using POS.Infrastructure.Data.Rows;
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

        List<InventoryMovementRow> saleOutMovements = await connection.QueryAsync<InventoryMovementRow>(
            @"SELECT *
                FROM inventory_movements
               WHERE source_document_type = ?
                 AND source_document_id = ?;",
            "sale",
            result.SaleId);

        Assert.Single(saleOutMovements);
        InventoryMovementRow movement = saleOutMovements[0];
        Assert.Equal((int)InventoryMovementType.SaleOut, movement.MovementType);
        Assert.Equal("branch-1", movement.BranchId);
        Assert.Equal("product-1", movement.ProductId);
        Assert.Equal(-2, movement.QuantityDelta);
    }

    /// <summary>
    /// Verifies checkout persists customer association and auto-creates customer when missing.
    /// </summary>
    [Fact]
    public async Task FinalizeAsync_WithCustomerId_ShouldPersistCustomerAssociation()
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
            customerId: "customer-001",
            requestedAtUtc: DateTime.UtcNow);

        CheckoutResult result = await service.FinalizeAsync(request);

        var persistedSale = await service.GetByIdAsync(result.SaleId);
        Assert.NotNull(persistedSale);
        Assert.Equal("customer-001", persistedSale!.CustomerId);

        int customerCount = await connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(1)
                FROM customers
               WHERE id = ?;",
            "customer-001");

        Assert.Equal(1, customerCount);

        string? displayName = await connection.ExecuteScalarAsync<string>(
            @"SELECT display_name
                FROM customers
               WHERE id = ?
               LIMIT 1;",
            "customer-001");

        Assert.Equal("customer-001", displayName);
    }

    /// <summary>
    /// Verifies checkout customer display name is persisted for customer profile records.
    /// </summary>
    [Fact]
    public async Task FinalizeAsync_WithCustomerDisplayName_ShouldPersistDisplayName()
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
            customerId: "customer-002",
            customerDisplayName: "John Buyer",
            requestedAtUtc: DateTime.UtcNow);

        CheckoutResult result = await service.FinalizeAsync(request);

        var persistedSale = await service.GetByIdAsync(result.SaleId);
        Assert.NotNull(persistedSale);
        Assert.Equal("customer-002", persistedSale!.CustomerId);

        string? displayName = await connection.ExecuteScalarAsync<string>(
            @"SELECT display_name
                FROM customers
               WHERE id = ?
               LIMIT 1;",
            "customer-002");

        Assert.Equal("John Buyer", displayName);
    }

    /// <summary>
    /// Verifies checkout updates existing customer display name when a new name is provided.
    /// </summary>
    [Fact]
    public async Task FinalizeAsync_WithExistingCustomer_ShouldUpdateDisplayName()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        await SeedBranchRegisterUserAndCatalogAsync(connection, now);
        await connection.ExecuteAsync(
            @"INSERT INTO customers (id, display_name, phone, email, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?);",
            "customer-003",
            "Legacy Name",
            null,
            null,
            now,
            now);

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
            customerId: "customer-003",
            customerDisplayName: "Updated Name",
            requestedAtUtc: DateTime.UtcNow);

        _ = await service.FinalizeAsync(request);

        string? displayName = await connection.ExecuteScalarAsync<string>(
            @"SELECT display_name
                FROM customers
               WHERE id = ?
               LIMIT 1;",
            "customer-003");

        Assert.Equal("Updated Name", displayName);
    }

    /// <summary>
    /// Verifies name-only checkout requests still create customer linkage with generated customer ID.
    /// </summary>
    [Fact]
    public async Task FinalizeAsync_WithCustomerDisplayNameOnly_ShouldGenerateCustomerId()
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
            customerId: null,
            customerDisplayName: "Walk-in Customer",
            requestedAtUtc: DateTime.UtcNow);

        CheckoutResult result = await service.FinalizeAsync(request);

        var persistedSale = await service.GetByIdAsync(result.SaleId);
        Assert.NotNull(persistedSale);
        Assert.NotNull(persistedSale!.CustomerId);
        Assert.StartsWith("customer-", persistedSale.CustomerId!, StringComparison.Ordinal);

        string? displayName = await connection.ExecuteScalarAsync<string>(
            @"SELECT display_name
                FROM customers
               WHERE id = ?
               LIMIT 1;",
            persistedSale.CustomerId!);

        Assert.Equal("Walk-in Customer", displayName);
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
        await service.VoidAsync(result.SaleId, "user-manager-1", DateTime.UtcNow);

        var persisted = await service.GetByIdAsync(result.SaleId);
        Assert.NotNull(persisted);
        Assert.Equal(SaleStatus.Voided, persisted!.Status);
        Assert.NotNull(persisted.VoidedAtUtc);

        List<InventoryMovementRow> reversalMovements = await connection.QueryAsync<InventoryMovementRow>(
            @"SELECT *
                FROM inventory_movements
               WHERE source_document_type = ?
                 AND source_document_id = ?;",
            "void",
            result.SaleId);

        Assert.Single(reversalMovements);
        InventoryMovementRow reversal = reversalMovements[0];
        Assert.Equal((int)InventoryMovementType.VoidReversal, reversal.MovementType);
        Assert.Equal(1, reversal.QuantityDelta);
        Assert.Equal("void_reversal", reversal.ReasonCode);

        List<AuditLogRow> voidAuditRows = await connection.QueryAsync<AuditLogRow>(
            @"SELECT *
                FROM audit_logs
               WHERE action = ?
                 AND entity_type = ?
                 AND entity_id = ?;",
            "sale.void",
            "sale",
            result.SaleId);

        Assert.Single(voidAuditRows);
        Assert.Equal("same_day_void", voidAuditRows[0].Details);

        string? voidActorUserId = await connection.ExecuteScalarAsync<string>(
            @"SELECT actor_user_id
                FROM audit_logs
               WHERE action = ?
                 AND entity_type = ?
                 AND entity_id = ?
               LIMIT 1;",
            "sale.void",
            "sale",
            result.SaleId);

        int? voidActorRole = await connection.ExecuteScalarAsync<int?>(
            @"SELECT actor_role
                FROM audit_logs
               WHERE action = ?
                 AND entity_type = ?
                 AND entity_id = ?
               LIMIT 1;",
            "sale.void",
            "sale",
            result.SaleId);

        Assert.Equal("user-manager-1", voidActorUserId);
        Assert.Equal((int)RoleType.Manager, voidActorRole);

        string? managerApprovalId = await connection.ExecuteScalarAsync<string>(
            "SELECT manager_approval_user_id FROM sales WHERE id = ? LIMIT 1;",
            result.SaleId);
        Assert.Equal("user-manager-1", managerApprovalId);
    }

    /// <summary>
    /// Verifies full refund status changes persist audit and inventory restoration movement.
    /// </summary>
    [Fact]
    public async Task MarkRefundedAsync_ShouldPersistRefundAuditEntry()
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
        await service.MarkRefundedAsync(result.SaleId, isFullyRefunded: true, managerApprovalUserId: "user-manager-1");

        var persisted = await service.GetByIdAsync(result.SaleId);
        Assert.NotNull(persisted);
        Assert.Equal(SaleStatus.RefundedFully, persisted!.Status);

        List<AuditLogRow> refundAuditRows = await connection.QueryAsync<AuditLogRow>(
            @"SELECT *
                FROM audit_logs
               WHERE action = ?
                 AND entity_type = ?
                 AND entity_id = ?;",
            "sale.refund.full",
            "sale",
            result.SaleId);

        Assert.Single(refundAuditRows);
        Assert.Equal("marked_fully_refunded", refundAuditRows[0].Details);

        string? refundActorUserId = await connection.ExecuteScalarAsync<string>(
            @"SELECT actor_user_id
                FROM audit_logs
               WHERE action = ?
                 AND entity_type = ?
                 AND entity_id = ?
               LIMIT 1;",
            "sale.refund.full",
            "sale",
            result.SaleId);

        int? refundActorRole = await connection.ExecuteScalarAsync<int?>(
            @"SELECT actor_role
                FROM audit_logs
               WHERE action = ?
                 AND entity_type = ?
                 AND entity_id = ?
               LIMIT 1;",
            "sale.refund.full",
            "sale",
            result.SaleId);

        Assert.Equal("user-manager-1", refundActorUserId);
        Assert.Equal((int)RoleType.Manager, refundActorRole);

        List<InventoryMovementRow> refundMovements = await connection.QueryAsync<InventoryMovementRow>(
            @"SELECT *
                FROM inventory_movements
               WHERE source_document_type = ?
                 AND source_document_id = ?;",
            "refund",
            result.SaleId);

        Assert.Single(refundMovements);
        InventoryMovementRow refundMovement = refundMovements[0];
        Assert.Equal((int)InventoryMovementType.RefundIn, refundMovement.MovementType);
        Assert.Equal(1, refundMovement.QuantityDelta);
        Assert.Equal("refund_in", refundMovement.ReasonCode);

        string? managerApprovalId = await connection.ExecuteScalarAsync<string>(
            "SELECT manager_approval_user_id FROM sales WHERE id = ? LIMIT 1;",
            result.SaleId);
        Assert.Equal("user-manager-1", managerApprovalId);
    }

    /// <summary>
    /// Verifies refunds are rejected for sales completed more than 30 days ago.
    /// </summary>
    [Fact]
    public async Task MarkRefundedAsync_OutsideThirtyDayWindow_ShouldThrow()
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
            requestedAtUtc: DateTime.UtcNow.AddDays(-31));

        CheckoutResult result = await service.FinalizeAsync(request);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.MarkRefundedAsync(result.SaleId, isFullyRefunded: true, managerApprovalUserId: "user-manager-1"));
    }

    /// <summary>
    /// Verifies non-manager approval users are rejected for privileged sale actions.
    /// </summary>
    [Fact]
    public async Task VoidAsync_CashierApprovalUser_ShouldThrow()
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

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.VoidAsync(result.SaleId, "user-cashier-1", DateTime.UtcNow));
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
            @"INSERT INTO users (id, username, display_name, password_hash, role, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?, ?, ?);",
            "user-manager-1",
            "manager1",
            "Manager 1",
            "sha256:test",
            (int)RoleType.Manager,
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

    private sealed class AuditLogRow
    {
        public string Id { get; init; } = string.Empty;
        public string Action { get; init; } = string.Empty;
        public string? EntityType { get; init; }
        public string? EntityId { get; init; }
        public string? Details { get; init; }
    }
}
