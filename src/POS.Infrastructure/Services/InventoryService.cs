// -----------------------------------------------------------------------------
// File: Services/InventoryService.cs
// Purpose: SQLite-backed inventory movement and stock query service.
// Scope: Step 9 inventory infrastructure.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Application.Abstractions;
using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Infrastructure.Data;
using POS.Infrastructure.Data.Rows;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides immutable inventory movement persistence and stock calculations.
/// </summary>
public sealed class InventoryService : IInventoryService
{
    private readonly ISqliteConnectionFactory _connectionFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="InventoryService"/> class.
    /// </summary>
    /// <param name="connectionFactory">SQLite connection factory.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="connectionFactory"/> is <see langword="null"/>.</exception>
    public InventoryService(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    /// <inheritdoc />
    public async Task RecordMovementAsync(InventoryMovement movement, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(movement);
        cancellationToken.ThrowIfCancellationRequested();

        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        string timestamp = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        await connection.ExecuteAsync(
            @"INSERT INTO inventory_movements (
                  id,
                  branch_id,
                  product_id,
                  product_variant_id,
                  movement_type,
                  quantity_delta,
                  reason_code,
                  source_document_type,
                  source_document_id,
                  occurred_at_utc,
                  created_at_utc,
                  updated_at_utc
              ) VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?, ?);",
            movement.Id,
            movement.BranchId,
            movement.ProductId,
            movement.ProductVariantId,
            (int)movement.MovementType,
            movement.QuantityDelta,
            movement.ReasonCode,
            movement.SourceDocumentType,
            movement.SourceDocumentId,
            movement.OccurredAtUtc.ToString("O", CultureInfo.InvariantCulture),
            timestamp,
            timestamp).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> GetOnHandAsync(
        string branchId,
        string productId,
        string? productVariantId = null,
        CancellationToken cancellationToken = default)
    {
        string normalizedBranchId = EnsureRequired(branchId, nameof(branchId));
        string normalizedProductId = EnsureRequired(productId, nameof(productId));
        string? normalizedVariantId = string.IsNullOrWhiteSpace(productVariantId) ? null : productVariantId.Trim();

        cancellationToken.ThrowIfCancellationRequested();
        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);

        long total = await connection.ExecuteScalarAsync<long>(
            @"SELECT ifnull(sum(quantity_delta), 0)
                FROM inventory_movements
               WHERE branch_id = ?
                 AND product_id = ?
                 AND ifnull(product_variant_id, '') = ifnull(?, '');",
            normalizedBranchId,
            normalizedProductId,
            normalizedVariantId).ConfigureAwait(false);

        if (total > int.MaxValue || total < int.MinValue)
        {
            throw new OverflowException("Computed on-hand quantity is outside Int32 range.");
        }

        return (int)total;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<InventoryMovement>> GetMovementsAsync(
        string branchId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        string normalizedBranchId = EnsureRequired(branchId, nameof(branchId));
        DateTime normalizedFromUtc = EnsureUtc(fromUtc, nameof(fromUtc));
        DateTime normalizedToUtc = EnsureUtc(toUtc, nameof(toUtc));

        if (normalizedToUtc < normalizedFromUtc)
        {
            throw new ArgumentException("End timestamp must be on or after start timestamp.", nameof(toUtc));
        }

        cancellationToken.ThrowIfCancellationRequested();
        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);

        List<InventoryMovementRow> rows = await connection.QueryAsync<InventoryMovementRow>(
            @"SELECT *
                FROM inventory_movements
               WHERE branch_id = ?
                 AND occurred_at_utc >= ?
                 AND occurred_at_utc <= ?
               ORDER BY occurred_at_utc DESC;",
            normalizedBranchId,
            normalizedFromUtc.ToString("O", CultureInfo.InvariantCulture),
            normalizedToUtc.ToString("O", CultureInfo.InvariantCulture)).ConfigureAwait(false);

        List<InventoryMovement> movements = new(rows.Count);
        foreach (InventoryMovementRow row in rows)
        {
            movements.Add(MapMovement(row));
        }

        return movements;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LowStockItemSnapshot>> GetLowStockAsync(
        string branchId,
        int maxResults = 100,
        CancellationToken cancellationToken = default)
    {
        string normalizedBranchId = EnsureRequired(branchId, nameof(branchId));
        if (maxResults <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxResults), "Max results must be greater than zero.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);

        List<LowStockRow> rows = await connection.QueryAsync<LowStockRow>(
            @"SELECT
                  p.id AS ProductId,
                  p.sku AS Sku,
                  p.name AS Name,
                  p.low_stock_threshold AS Threshold,
                  ifnull(sum(m.quantity_delta), 0) AS OnHand
              FROM products p
              LEFT JOIN inventory_movements m
                ON m.branch_id = ?
               AND m.product_id = p.id
               AND ifnull(m.product_variant_id, '') = ''
             WHERE p.is_active = 1
               AND p.low_stock_threshold IS NOT NULL
             GROUP BY p.id, p.sku, p.name, p.low_stock_threshold
            HAVING ifnull(sum(m.quantity_delta), 0) <= p.low_stock_threshold
             ORDER BY (p.low_stock_threshold - ifnull(sum(m.quantity_delta), 0)) DESC,
                      p.name COLLATE NOCASE ASC
             LIMIT ?;",
            normalizedBranchId,
            maxResults).ConfigureAwait(false);

        return rows
            .Select(static row => new LowStockItemSnapshot(
                row.ProductId,
                row.Sku,
                row.Name,
                row.OnHand,
                row.Threshold))
            .ToArray();
    }

    private static InventoryMovement MapMovement(InventoryMovementRow row)
    {
        if (!Enum.IsDefined(typeof(InventoryMovementType), row.MovementType))
        {
            throw new InvalidOperationException($"Invalid movement type value '{row.MovementType}' in persisted data.");
        }

        DateTime occurredAtUtc = ParseUtc(row.OccurredAtUtc);
        return new InventoryMovement(
            row.Id,
            row.BranchId,
            row.ProductId,
            row.ProductVariantId,
            (InventoryMovementType)row.MovementType,
            row.QuantityDelta,
            row.ReasonCode,
            row.SourceDocumentType,
            row.SourceDocumentId,
            occurredAtUtc);
    }

    private static string EnsureRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        return value.Trim();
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

        throw new InvalidOperationException("Persisted inventory movement timestamp is invalid.");
    }

    private sealed class LowStockRow
    {
        public string ProductId { get; init; } = string.Empty;
        public string Sku { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public int OnHand { get; init; }
        public int Threshold { get; init; }
    }
}
