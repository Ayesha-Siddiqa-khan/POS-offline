// -----------------------------------------------------------------------------
// File: Services/ReportService.cs
// Purpose: SQLite-backed sales and inventory summary reporting service.
// Scope: Step 11 reporting infrastructure.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Application.Abstractions;
using POS.Application.DTOs;
using POS.Domain.Enums;
using POS.Domain.ValueObjects;
using POS.Infrastructure.Data;
using POS.Infrastructure.Data.Rows;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides local on-device summary reports for sales and inventory activity.
/// </summary>
public sealed class ReportService : IReportService
{
    private readonly ISqliteConnectionFactory _connectionFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportService"/> class.
    /// </summary>
    /// <param name="connectionFactory">SQLite connection factory.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="connectionFactory"/> is <see langword="null"/>.</exception>
    public ReportService(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    /// <inheritdoc />
    public async Task<SalesReportSnapshot> GetSalesSummaryAsync(
        ReportFilter filter,
        string currencyCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        string normalizedCurrency = EnsureCurrency(currencyCode, nameof(currencyCode));

        cancellationToken.ThrowIfCancellationRequested();
        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);

        List<SaleRow> saleRows = await connection.QueryAsync<SaleRow>(
            @"SELECT *
                FROM sales
               WHERE created_at_utc >= ?
                 AND created_at_utc <= ?
                 AND (? IS NULL OR branch_id = ?)
                 AND (? IS NULL OR register_id = ?)
               ORDER BY created_at_utc DESC;",
            filter.FromUtc.ToString("O", CultureInfo.InvariantCulture),
            filter.ToUtc.ToString("O", CultureInfo.InvariantCulture),
            filter.BranchId,
            filter.BranchId,
            filter.RegisterId,
            filter.RegisterId).ConfigureAwait(false);

        IEnumerable<SaleRow> filtered = saleRows.Where(static row => Enum.IsDefined(typeof(SaleStatus), row.Status));
        filtered = ApplySaleStatusFilters(filtered, filter);
        filtered = ApplySaleSearchFilter(filtered, filter.SearchText);

        long grossMinor = 0;
        long taxMinor = 0;
        int completedCount = 0;
        int voidedCount = 0;
        int refundedCount = 0;

        foreach (SaleRow row in filtered)
        {
            SaleStatus status = (SaleStatus)row.Status;

            grossMinor = checked(grossMinor + row.TotalMinor);
            taxMinor = checked(taxMinor + row.TaxTotalMinor);

            if (status == SaleStatus.Completed)
            {
                completedCount++;
            }
            else if (status == SaleStatus.Voided)
            {
                voidedCount++;
            }
            else if (status is SaleStatus.RefundedPartially or SaleStatus.RefundedFully)
            {
                refundedCount++;
            }
        }

        long netMinor = checked(grossMinor - taxMinor);
        return new SalesReportSnapshot(
            new Money(grossMinor, normalizedCurrency),
            new Money(taxMinor, normalizedCurrency),
            new Money(netMinor, normalizedCurrency),
            completedCount,
            voidedCount,
            refundedCount);
    }

    /// <inheritdoc />
    public async Task<InventoryReportSnapshot> GetInventorySummaryAsync(
        ReportFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        cancellationToken.ThrowIfCancellationRequested();

        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        List<InventoryMovementRow> rows = await connection.QueryAsync<InventoryMovementRow>(
            @"SELECT *
                FROM inventory_movements
               WHERE occurred_at_utc >= ?
                 AND occurred_at_utc <= ?
                 AND (? IS NULL OR branch_id = ?)
               ORDER BY occurred_at_utc DESC;",
            filter.FromUtc.ToString("O", CultureInfo.InvariantCulture),
            filter.ToUtc.ToString("O", CultureInfo.InvariantCulture),
            filter.BranchId,
            filter.BranchId).ConfigureAwait(false);

        IEnumerable<InventoryMovementRow> filtered = ApplyInventorySearchFilter(rows, filter.SearchText);
        int totalMovements = 0;
        int netDelta = 0;
        HashSet<string> productIds = new(StringComparer.Ordinal);

        foreach (InventoryMovementRow row in filtered)
        {
            totalMovements++;
            netDelta = checked(netDelta + row.QuantityDelta);
            productIds.Add(row.ProductId);
        }

        return new InventoryReportSnapshot(
            DistinctProductCount: productIds.Count,
            TotalMovementCount: totalMovements,
            NetQuantityDelta: netDelta);
    }

    private static IEnumerable<SaleRow> ApplySaleStatusFilters(IEnumerable<SaleRow> rows, ReportFilter filter)
    {
        foreach (SaleRow row in rows)
        {
            SaleStatus status = (SaleStatus)row.Status;

            if (!filter.IncludeVoidedSales && status == SaleStatus.Voided)
            {
                continue;
            }

            if (!filter.IncludeRefundedSales && status is SaleStatus.RefundedPartially or SaleStatus.RefundedFully)
            {
                continue;
            }

            yield return row;
        }
    }

    private static IEnumerable<SaleRow> ApplySaleSearchFilter(IEnumerable<SaleRow> rows, string? searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return rows;
        }

        string term = searchText.Trim();
        return rows.Where(row =>
            row.Id.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(row.CustomerId) && row.CustomerId.Contains(term, StringComparison.OrdinalIgnoreCase)));
    }

    private static IEnumerable<InventoryMovementRow> ApplyInventorySearchFilter(
        IEnumerable<InventoryMovementRow> rows,
        string? searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return rows;
        }

        string term = searchText.Trim();
        return rows.Where(row =>
            row.ProductId.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            (!string.IsNullOrWhiteSpace(row.SourceDocumentType) && row.SourceDocumentType.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
            (!string.IsNullOrWhiteSpace(row.SourceDocumentId) && row.SourceDocumentId.Contains(term, StringComparison.OrdinalIgnoreCase)));
    }

    private static string EnsureCurrency(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Currency code is required.", parameterName);
        }

        string normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || !normalized.All(char.IsLetter))
        {
            throw new ArgumentException("Currency code must be a 3-letter value.", parameterName);
        }

        return normalized;
    }
}
