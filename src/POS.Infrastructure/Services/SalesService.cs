// -----------------------------------------------------------------------------
// File: Services/SalesService.cs
// Purpose: SQLite-backed sales lifecycle service.
// Scope: Step 10 sales infrastructure.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Application.Abstractions;
using POS.Application.DTOs;
using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Domain.ValueObjects;
using POS.Infrastructure.Data;
using POS.Infrastructure.Data.Rows;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides draft creation, checkout finalization, and sale status transitions.
/// </summary>
public sealed class SalesService : ISalesService
{
    private static readonly TimeSpan RefundWindow = TimeSpan.FromDays(30);

    private readonly ISqliteConnectionFactory _connectionFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="SalesService"/> class.
    /// </summary>
    /// <param name="connectionFactory">SQLite connection factory.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="connectionFactory"/> is <see langword="null"/>.</exception>
    public SalesService(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    /// <inheritdoc />
    public async Task<Sale> CreateDraftAsync(
        string branchId,
        string registerId,
        string cashierUserId,
        string currencyCode,
        CancellationToken cancellationToken = default)
    {
        string normalizedBranchId = EnsureRequired(branchId, nameof(branchId));
        string normalizedRegisterId = EnsureRequired(registerId, nameof(registerId));
        string normalizedCashierUserId = EnsureRequired(cashierUserId, nameof(cashierUserId));
        string normalizedCurrency = EnsureCurrency(currencyCode, nameof(currencyCode));

        var sale = new Sale(
            Guid.NewGuid().ToString("N"),
            normalizedBranchId,
            normalizedRegisterId,
            normalizedCashierUserId,
            normalizedCurrency,
            DateTime.UtcNow);

        cancellationToken.ThrowIfCancellationRequested();
        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await InsertSaleRowAsync(connection, sale).ConfigureAwait(false);

        return sale;
    }

    /// <inheritdoc />
    public async Task<CheckoutResult> FinalizeAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        Sale sale = BuildSaleAggregateFromCheckout(request);
        sale.FinalizeSale(request.RequestedAtUtc);

        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        string completedAtUtc = sale.CompletedAtUtc?.ToString("O", CultureInfo.InvariantCulture)
            ?? DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        await connection.RunInTransactionAsync(db =>
        {
            string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

            if (!string.IsNullOrWhiteSpace(sale.CustomerId))
            {
                string resolvedDisplayName = string.IsNullOrWhiteSpace(request.CustomerDisplayName)
                    ? sale.CustomerId
                    : request.CustomerDisplayName.Trim();

                // Auto-create minimal customer record when a checkout references a new customer ID.
                db.Execute(
                    @"INSERT OR IGNORE INTO customers (
                          id, display_name, phone, email, created_at_utc, updated_at_utc
                      ) VALUES (?, ?, ?, ?, ?, ?);",
                    sale.CustomerId,
                    resolvedDisplayName,
                    null,
                    null,
                    now,
                    now);

                // Keep profile display name fresh when cashier supplies updated customer name.
                db.Execute(
                    @"UPDATE customers
                         SET display_name = ?,
                             updated_at_utc = ?
                       WHERE id = ?;",
                    resolvedDisplayName,
                    now,
                    sale.CustomerId);
            }

            db.Execute(
                @"INSERT INTO sales (
                      id, branch_id, register_id, cashier_user_id, customer_id, source_sale_id, manager_approval_user_id,
                      currency_code, status, subtotal_minor, tax_total_minor, total_minor, paid_total_minor,
                      completed_at_utc, voided_at_utc, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                sale.Id,
                sale.BranchId,
                sale.RegisterId,
                sale.CashierUserId,
                sale.CustomerId,
                null,
                null,
                sale.CurrencyCode,
                (int)sale.Status,
                sale.Subtotal.MinorAmount,
                sale.TaxTotal.MinorAmount,
                sale.Total.MinorAmount,
                sale.PaidTotal.MinorAmount,
                completedAtUtc,
                null,
                now,
                now);

            foreach (SaleLine line in sale.Lines)
            {
                db.Execute(
                    @"INSERT INTO sale_lines (
                          id, sale_id, line_number, product_id, product_variant_id, quantity, unit_price_minor,
                          tax_code, tax_rate_basis_points, is_tax_inclusive, line_subtotal_minor, tax_amount_minor, line_total_minor,
                          currency_code, created_at_utc, updated_at_utc
                      ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                    line.Id,
                    sale.Id,
                    line.LineNumber,
                    line.ProductId,
                    line.ProductVariantId,
                    line.Quantity,
                    line.UnitPrice.MinorAmount,
                    line.TaxCode,
                    line.TaxRateBasisPoints,
                    line.IsTaxInclusive ? 1 : 0,
                    line.LineSubtotal.MinorAmount,
                    line.TaxAmount.MinorAmount,
                    line.LineTotal.MinorAmount,
                    line.LineTotal.CurrencyCode,
                    now,
                    now);

                // Keep inventory movement immutable and transactionally aligned with sale commit.
                db.Execute(
                    @"INSERT INTO inventory_movements (
                          id, branch_id, product_id, product_variant_id, movement_type, quantity_delta,
                          reason_code, source_document_type, source_document_id, occurred_at_utc, created_at_utc, updated_at_utc
                      ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                    Guid.NewGuid().ToString("N"),
                    sale.BranchId,
                    line.ProductId,
                    line.ProductVariantId,
                    (int)InventoryMovementType.SaleOut,
                    -line.Quantity,
                    null,
                    "sale",
                    sale.Id,
                    completedAtUtc,
                    now,
                    now);
            }

            foreach (Payment payment in sale.Payments)
            {
                db.Execute(
                    @"INSERT INTO payments (
                          id, sale_id, method, amount_minor, currency_code, reference, paid_at_utc, created_at_utc, updated_at_utc
                      ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);",
                    payment.Id,
                    sale.Id,
                    (int)payment.Method,
                    payment.Amount.MinorAmount,
                    payment.Amount.CurrencyCode,
                    payment.Reference,
                    payment.PaidAtUtc.ToString("O", CultureInfo.InvariantCulture),
                    now,
                    now);
            }
        }).ConfigureAwait(false);

        long changeDueMinor = sale.PaidTotal.MinorAmount - sale.Total.MinorAmount;
        return new CheckoutResult(
            sale.Id,
            sale.Status,
            sale.CurrencyCode,
            sale.Subtotal.MinorAmount,
            sale.TaxTotal.MinorAmount,
            sale.Total.MinorAmount,
            sale.PaidTotal.MinorAmount,
            changeDueMinor,
            sale.CompletedAtUtc ?? request.RequestedAtUtc,
            sale.Payments.Select(static payment => payment.Id).ToArray());
    }

    /// <inheritdoc />
    public async Task<Sale?> GetByIdAsync(string saleId, CancellationToken cancellationToken = default)
    {
        string normalizedSaleId = EnsureRequired(saleId, nameof(saleId));
        cancellationToken.ThrowIfCancellationRequested();

        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        List<SaleRow> saleRows = await connection.QueryAsync<SaleRow>(
            "SELECT * FROM sales WHERE id = ? LIMIT 1;",
            normalizedSaleId).ConfigureAwait(false);

        SaleRow? saleRow = saleRows.Count > 0 ? saleRows[0] : null;
        if (saleRow is null)
        {
            return null;
        }

        Sale sale = new(
            saleRow.Id,
            saleRow.BranchId,
            saleRow.RegisterId,
            saleRow.CashierUserId,
            saleRow.CurrencyCode,
            ParseUtc(saleRow.CreatedAtUtc));

        sale.SetCustomer(saleRow.CustomerId, ParseUtc(saleRow.UpdatedAtUtc));

        List<SaleLineRow> lineRows = await connection.QueryAsync<SaleLineRow>(
            @"SELECT *
                FROM sale_lines
               WHERE sale_id = ?
               ORDER BY line_number ASC;",
            normalizedSaleId).ConfigureAwait(false);

        foreach (SaleLineRow lineRow in lineRows)
        {
            SaleLine line = new(
                lineRow.Id,
                lineRow.LineNumber,
                lineRow.ProductId,
                lineRow.ProductVariantId,
                lineRow.Quantity,
                new Money(lineRow.UnitPriceMinor, lineRow.CurrencyCode),
                new TaxRule(lineRow.TaxCode, lineRow.TaxRateBasisPoints, lineRow.IsTaxInclusive == 1),
                ParseUtc(lineRow.CreatedAtUtc));

            sale.AddLine(line, ParseUtc(lineRow.UpdatedAtUtc));
        }

        List<PaymentRow> paymentRows = await connection.QueryAsync<PaymentRow>(
            @"SELECT *
                FROM payments
               WHERE sale_id = ?
               ORDER BY paid_at_utc ASC;",
            normalizedSaleId).ConfigureAwait(false);

        foreach (PaymentRow paymentRow in paymentRows)
        {
            if (!Enum.IsDefined(typeof(PaymentMethod), paymentRow.Method))
            {
                throw new InvalidOperationException($"Invalid payment method value '{paymentRow.Method}' in persisted data.");
            }

            Payment payment = new(
                paymentRow.Id,
                paymentRow.SaleId,
                (PaymentMethod)paymentRow.Method,
                new Money(paymentRow.AmountMinor, paymentRow.CurrencyCode),
                paymentRow.Reference,
                ParseUtc(paymentRow.PaidAtUtc));

            sale.AddPayment(payment, ParseUtc(paymentRow.UpdatedAtUtc));
        }

        ApplyPersistedStatus(sale, saleRow);
        return sale;
    }

    /// <inheritdoc />
    public async Task VoidAsync(
        string saleId,
        string managerApprovalUserId,
        DateTime currentUtc,
        CancellationToken cancellationToken = default)
    {
        DateTime normalizedCurrentUtc = EnsureUtc(currentUtc, nameof(currentUtc));
        string normalizedManagerApprovalUserId = EnsureRequired(managerApprovalUserId, nameof(managerApprovalUserId));
        Sale sale = await GetByIdAsync(saleId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Sale '{saleId}' was not found.");

        sale.Void(normalizedCurrentUtc, normalizedCurrentUtc);

        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureManagerApprovalAsync(connection, normalizedManagerApprovalUserId).ConfigureAwait(false);
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        string voidedAtUtc = sale.VoidedAtUtc?.ToString("O", CultureInfo.InvariantCulture)
            ?? normalizedCurrentUtc.ToString("O", CultureInfo.InvariantCulture);

        await connection.RunInTransactionAsync(db =>
        {
            db.Execute(
                @"UPDATE sales
                     SET status = ?,
                         manager_approval_user_id = ?,
                         voided_at_utc = ?,
                         updated_at_utc = ?
                   WHERE id = ?;",
                (int)sale.Status,
                normalizedManagerApprovalUserId,
                voidedAtUtc,
                now,
                sale.Id);

            foreach (SaleLine line in sale.Lines)
            {
                // Reversal movement restores stock removed by completed sale.
                db.Execute(
                    @"INSERT INTO inventory_movements (
                          id, branch_id, product_id, product_variant_id, movement_type, quantity_delta,
                          reason_code, source_document_type, source_document_id, occurred_at_utc, created_at_utc, updated_at_utc
                      ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                    Guid.NewGuid().ToString("N"),
                    sale.BranchId,
                    line.ProductId,
                    line.ProductVariantId,
                    (int)InventoryMovementType.VoidReversal,
                    line.Quantity,
                    "void_reversal",
                    "void",
                    sale.Id,
                    voidedAtUtc,
                    now,
                    now);
            }

            InsertAuditLogRow(
                db,
                action: "sale.void",
                actorUserId: normalizedManagerApprovalUserId,
                actorRole: (int)RoleType.Manager,
                entityType: "sale",
                entityId: sale.Id,
                details: "same_day_void",
                occurredAtUtc: voidedAtUtc,
                createdAtUtc: now);
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task MarkRefundedAsync(
        string saleId,
        bool isFullyRefunded,
        string managerApprovalUserId,
        CancellationToken cancellationToken = default)
    {
        string normalizedManagerApprovalUserId = EnsureRequired(managerApprovalUserId, nameof(managerApprovalUserId));
        Sale sale = await GetByIdAsync(saleId, cancellationToken).ConfigureAwait(false)
            ?? throw new KeyNotFoundException($"Sale '{saleId}' was not found.");

        DateTime nowUtc = DateTime.UtcNow;
        EnsureRefundWithinWindow(sale, nowUtc);

        SaleStatus previousStatus = sale.Status;
        sale.MarkRefunded(isFullyRefunded, nowUtc);

        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await EnsureManagerApprovalAsync(connection, normalizedManagerApprovalUserId).ConfigureAwait(false);
        string now = nowUtc.ToString("O", CultureInfo.InvariantCulture);
        string action = isFullyRefunded ? "sale.refund.full" : "sale.refund.partial";
        bool shouldInsertRefundInMovements =
            isFullyRefunded &&
            previousStatus != SaleStatus.RefundedFully &&
            sale.Status == SaleStatus.RefundedFully;

        await connection.RunInTransactionAsync(db =>
        {
            db.Execute(
                @"UPDATE sales
                     SET status = ?,
                         manager_approval_user_id = ?,
                         updated_at_utc = ?
                   WHERE id = ?;",
                (int)sale.Status,
                normalizedManagerApprovalUserId,
                now,
                sale.Id);

            if (shouldInsertRefundInMovements)
            {
                foreach (SaleLine line in sale.Lines)
                {
                    // Full refund restores previously sold quantities to inventory.
                    db.Execute(
                        @"INSERT INTO inventory_movements (
                              id, branch_id, product_id, product_variant_id, movement_type, quantity_delta,
                              reason_code, source_document_type, source_document_id, occurred_at_utc, created_at_utc, updated_at_utc
                          ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
                        Guid.NewGuid().ToString("N"),
                        sale.BranchId,
                        line.ProductId,
                        line.ProductVariantId,
                        (int)InventoryMovementType.RefundIn,
                        line.Quantity,
                        "refund_in",
                        "refund",
                        sale.Id,
                        now,
                        now,
                        now);
                }
            }

            InsertAuditLogRow(
                db,
                action,
                actorUserId: normalizedManagerApprovalUserId,
                actorRole: (int)RoleType.Manager,
                entityType: "sale",
                entityId: sale.Id,
                details: isFullyRefunded ? "marked_fully_refunded" : "marked_partially_refunded",
                occurredAtUtc: now,
                createdAtUtc: now);
        }).ConfigureAwait(false);
    }

    private static async Task EnsureManagerApprovalAsync(
        SQLite.SQLiteAsyncConnection connection,
        string managerApprovalUserId)
    {
        int userExists = await connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(1)
                FROM users
               WHERE id = ?;",
            managerApprovalUserId).ConfigureAwait(false);

        if (userExists == 0)
        {
            throw new InvalidOperationException("Manager approval user was not found.");
        }

        int activeMatch = await connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(1)
                FROM users
               WHERE id = ?
                 AND is_active = 1;",
            managerApprovalUserId).ConfigureAwait(false);

        if (activeMatch == 0)
        {
            throw new InvalidOperationException("Manager approval user is inactive.");
        }

        int managerRoleMatch = await connection.ExecuteScalarAsync<int>(
            @"SELECT COUNT(1)
                FROM users
               WHERE id = ?
                 AND role = ?;",
            managerApprovalUserId,
            (int)RoleType.Manager).ConfigureAwait(false);

        if (managerRoleMatch == 0)
        {
            throw new InvalidOperationException("Manager approval requires a user with manager role.");
        }
    }

    private static void EnsureRefundWithinWindow(Sale sale, DateTime currentUtc)
    {
        DateTime normalizedCurrentUtc = EnsureUtc(currentUtc, nameof(currentUtc));
        DateTime? completedAtUtc = sale.CompletedAtUtc;
        if (completedAtUtc is null)
        {
            throw new InvalidOperationException("Refund requires a completed sale timestamp.");
        }

        TimeSpan elapsed = normalizedCurrentUtc - completedAtUtc.Value;
        if (elapsed > RefundWindow)
        {
            throw new InvalidOperationException("Refund is allowed only within 30 days of sale completion.");
        }
    }

    private static Sale BuildSaleAggregateFromCheckout(CheckoutRequest request)
    {
        var sale = new Sale(
            Guid.NewGuid().ToString("N"),
            request.BranchId,
            request.RegisterId,
            request.CashierUserId,
            request.CurrencyCode,
            request.RequestedAtUtc);

        string? resolvedCustomerId = ResolveCustomerId(request);
        if (!string.IsNullOrWhiteSpace(resolvedCustomerId))
        {
            sale.SetCustomer(resolvedCustomerId, request.RequestedAtUtc);
        }

        int lineNumber = 1;
        foreach (CheckoutLineRequest lineRequest in request.Lines)
        {
            var line = new SaleLine(
                Guid.NewGuid().ToString("N"),
                lineNumber++,
                lineRequest.ProductId,
                lineRequest.ProductVariantId,
                lineRequest.Quantity,
                new Money(lineRequest.UnitPriceMinor, request.CurrencyCode),
                new TaxRule(lineRequest.TaxCode, lineRequest.TaxRateBasisPoints, lineRequest.IsTaxInclusive),
                request.RequestedAtUtc);

            sale.AddLine(line, request.RequestedAtUtc);
        }

        foreach (CheckoutPaymentRequest paymentRequest in request.Payments)
        {
            var payment = new Payment(
                Guid.NewGuid().ToString("N"),
                sale.Id,
                paymentRequest.Method,
                new Money(paymentRequest.AmountMinor, request.CurrencyCode),
                paymentRequest.Reference,
                request.RequestedAtUtc);

            sale.AddPayment(payment, request.RequestedAtUtc);
        }

        return sale;
    }

    private static string? ResolveCustomerId(CheckoutRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.CustomerId))
        {
            return request.CustomerId.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.CustomerDisplayName))
        {
            // Service-level fallback to preserve customer linkage even when callers pass name-only input.
            return $"customer-{Guid.NewGuid():N}";
        }

        return null;
    }

    private static async Task InsertSaleRowAsync(SQLite.SQLiteAsyncConnection connection, Sale sale)
    {
        string now = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
        await connection.ExecuteAsync(
            @"INSERT INTO sales (
                  id, branch_id, register_id, cashier_user_id, customer_id, source_sale_id, manager_approval_user_id,
                  currency_code, status, subtotal_minor, tax_total_minor, total_minor, paid_total_minor,
                  completed_at_utc, voided_at_utc, created_at_utc, updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
            sale.Id,
            sale.BranchId,
            sale.RegisterId,
            sale.CashierUserId,
            sale.CustomerId,
            null,
            null,
            sale.CurrencyCode,
            (int)sale.Status,
            sale.Subtotal.MinorAmount,
            sale.TaxTotal.MinorAmount,
            sale.Total.MinorAmount,
            sale.PaidTotal.MinorAmount,
            sale.CompletedAtUtc?.ToString("O", CultureInfo.InvariantCulture),
            sale.VoidedAtUtc?.ToString("O", CultureInfo.InvariantCulture),
            now,
            now).ConfigureAwait(false);
    }

    private static void InsertAuditLogRow(
        SQLite.SQLiteConnection connection,
        string action,
        string? actorUserId,
        int? actorRole,
        string? entityType,
        string? entityId,
        string? details,
        string occurredAtUtc,
        string createdAtUtc)
    {
        connection.Execute(
            @"INSERT INTO audit_logs (
                  id, action, actor_user_id, actor_role, entity_type, entity_id, details, occurred_at_utc, created_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?);",
            Guid.NewGuid().ToString("N"),
            action,
            actorUserId,
            actorRole,
            entityType,
            entityId,
            details,
            occurredAtUtc,
            createdAtUtc);
    }

    private static void ApplyPersistedStatus(Sale sale, SaleRow saleRow)
    {
        if (!Enum.IsDefined(typeof(SaleStatus), saleRow.Status))
        {
            throw new InvalidOperationException($"Invalid sale status value '{saleRow.Status}' in persisted data.");
        }

        SaleStatus status = (SaleStatus)saleRow.Status;
        if (status == SaleStatus.Draft)
        {
            return;
        }

        DateTime completedAt = ParseUtc(saleRow.CompletedAtUtc ?? saleRow.CreatedAtUtc);
        sale.FinalizeSale(completedAt);

        if (status == SaleStatus.Voided)
        {
            DateTime voidedAt = ParseUtc(saleRow.VoidedAtUtc ?? saleRow.UpdatedAtUtc);
            sale.Void(voidedAt, voidedAt);
            return;
        }

        if (status == SaleStatus.RefundedPartially)
        {
            sale.MarkRefunded(false, ParseUtc(saleRow.UpdatedAtUtc));
            return;
        }

        if (status == SaleStatus.RefundedFully)
        {
            sale.MarkRefunded(true, ParseUtc(saleRow.UpdatedAtUtc));
        }
    }

    private static string EnsureRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        return value.Trim();
    }

    private static string EnsureCurrency(string value, string parameterName)
    {
        string normalized = EnsureRequired(value, parameterName).ToUpperInvariant();
        if (normalized.Length != 3 || !normalized.All(char.IsLetter))
        {
            throw new ArgumentException("Currency code must be a 3-letter value.", parameterName);
        }

        return normalized;
    }

    private static DateTime EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind == DateTimeKind.Unspecified)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Timestamp kind must be UTC or Local.");
        }

        return value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
    }

    private static DateTime ParseUtc(string value)
    {
        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
        {
            return parsed.Kind == DateTimeKind.Utc ? parsed : parsed.ToUniversalTime();
        }

        throw new InvalidOperationException("Persisted sale timestamp is invalid.");
    }

}
