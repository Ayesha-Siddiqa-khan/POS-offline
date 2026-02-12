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
    private static readonly IReadOnlyDictionary<string, string> EmptyCustomerDisplayNames =
        new Dictionary<string, string>(0, StringComparer.Ordinal);
    private static readonly IReadOnlyDictionary<string, ProductSearchMetadata> EmptyProductSearchMetadata =
        new Dictionary<string, ProductSearchMetadata>(0, StringComparer.Ordinal);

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
        List<SaleRow> candidateRows = filtered.ToList();

        IReadOnlyDictionary<string, string> customerDisplayNames = string.IsNullOrWhiteSpace(filter.SearchText)
            ? EmptyCustomerDisplayNames
            : await LoadCustomerDisplayNamesAsync(connection, candidateRows).ConfigureAwait(false);

        filtered = ApplySaleSearchFilter(candidateRows, filter.SearchText, customerDisplayNames);

        long grossMinor = 0;
        long taxMinor = 0;
        int completedCount = 0;
        int voidedCount = 0;
        int refundedCount = 0;
        HashSet<string> includedSaleIds = new(StringComparer.Ordinal);

        foreach (SaleRow row in filtered)
        {
            SaleStatus status = (SaleStatus)row.Status;
            includedSaleIds.Add(row.Id);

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

        long cashPaymentMinor = 0;
        long manualCardPaymentMinor = 0;
        int cashPaymentCount = 0;
        int manualCardPaymentCount = 0;

        List<PaymentRow> paymentRows = await LoadPaymentsForSaleIdsAsync(connection, includedSaleIds).ConfigureAwait(false);
        foreach (PaymentRow payment in paymentRows)
        {
            if (!Enum.IsDefined(typeof(PaymentMethod), payment.Method))
            {
                continue;
            }

            PaymentMethod method = (PaymentMethod)payment.Method;
            if (method == PaymentMethod.Cash)
            {
                cashPaymentMinor = checked(cashPaymentMinor + payment.AmountMinor);
                cashPaymentCount++;
            }
            else if (method == PaymentMethod.ManualCard)
            {
                manualCardPaymentMinor = checked(manualCardPaymentMinor + payment.AmountMinor);
                manualCardPaymentCount++;
            }
        }

        long netMinor = checked(grossMinor - taxMinor);
        return new SalesReportSnapshot(
            new Money(grossMinor, normalizedCurrency),
            new Money(taxMinor, normalizedCurrency),
            new Money(netMinor, normalizedCurrency),
            completedCount,
            voidedCount,
            refundedCount,
            new Money(cashPaymentMinor, normalizedCurrency),
            new Money(manualCardPaymentMinor, normalizedCurrency),
            cashPaymentCount,
            manualCardPaymentCount);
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

        IReadOnlyDictionary<string, ProductSearchMetadata> productSearchMetadata = string.IsNullOrWhiteSpace(filter.SearchText)
            ? EmptyProductSearchMetadata
            : await LoadProductSearchMetadataAsync(connection, rows).ConfigureAwait(false);

        IEnumerable<InventoryMovementRow> filtered = ApplyInventorySearchFilter(rows, filter.SearchText, productSearchMetadata);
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

    private static Task<List<PaymentRow>> LoadPaymentsForSaleIdsAsync(
        SQLite.SQLiteAsyncConnection connection,
        IReadOnlyCollection<string> saleIds)
    {
        if (saleIds.Count == 0)
        {
            return Task.FromResult(new List<PaymentRow>());
        }

        string placeholders = string.Join(", ", saleIds.Select(static _ => "?"));
        string sql = $@"SELECT *
                          FROM payments
                         WHERE sale_id IN ({placeholders});";

        object[] args = saleIds.Cast<object>().ToArray();
        return connection.QueryAsync<PaymentRow>(sql, args);
    }

    private static IEnumerable<SaleRow> ApplySaleSearchFilter(IEnumerable<SaleRow> rows, string? searchText)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return rows;
        }

        string term = searchText.Trim();
        return rows.Where(row => MatchesSaleSearch(row, term, EmptyCustomerDisplayNames));
    }

    private static IEnumerable<SaleRow> ApplySaleSearchFilter(
        IEnumerable<SaleRow> rows,
        string? searchText,
        IReadOnlyDictionary<string, string> customerDisplayNames)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return rows;
        }

        string term = searchText.Trim();
        return rows.Where(row => MatchesSaleSearch(row, term, customerDisplayNames));
    }

    private static bool MatchesSaleSearch(
        SaleRow row,
        string term,
        IReadOnlyDictionary<string, string> customerDisplayNames)
    {
        if (row.Id.Contains(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(row.CustomerId))
        {
            if (row.CustomerId.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (customerDisplayNames.TryGetValue(row.CustomerId, out string? displayName) &&
                !string.IsNullOrWhiteSpace(displayName) &&
                displayName.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<IReadOnlyDictionary<string, string>> LoadCustomerDisplayNamesAsync(
        SQLite.SQLiteAsyncConnection connection,
        IReadOnlyCollection<SaleRow> saleRows)
    {
        HashSet<string> customerIds = new(StringComparer.Ordinal);
        foreach (SaleRow row in saleRows)
        {
            if (!string.IsNullOrWhiteSpace(row.CustomerId))
            {
                customerIds.Add(row.CustomerId);
            }
        }

        if (customerIds.Count == 0)
        {
            return EmptyCustomerDisplayNames;
        }

        string placeholders = string.Join(", ", customerIds.Select(static _ => "?"));
        string sql = $@"SELECT id AS Id, display_name AS DisplayName
                          FROM customers
                         WHERE id IN ({placeholders});";
        object[] args = customerIds.Cast<object>().ToArray();

        List<CustomerDisplayNameLookupRow> rows =
            await connection.QueryAsync<CustomerDisplayNameLookupRow>(sql, args).ConfigureAwait(false);

        var result = new Dictionary<string, string>(rows.Count, StringComparer.Ordinal);
        foreach (CustomerDisplayNameLookupRow row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.Id))
            {
                result[row.Id] = row.DisplayName;
            }
        }

        return result;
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
        return rows.Where(row => MatchesInventorySearch(row, term, EmptyProductSearchMetadata));
    }

    private static IEnumerable<InventoryMovementRow> ApplyInventorySearchFilter(
        IEnumerable<InventoryMovementRow> rows,
        string? searchText,
        IReadOnlyDictionary<string, ProductSearchMetadata> productSearchMetadata)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return rows;
        }

        string term = searchText.Trim();
        return rows.Where(row => MatchesInventorySearch(row, term, productSearchMetadata));
    }

    private static bool MatchesInventorySearch(
        InventoryMovementRow row,
        string term,
        IReadOnlyDictionary<string, ProductSearchMetadata> productSearchMetadata)
    {
        if (row.ProductId.Contains(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(row.ProductVariantId) &&
            row.ProductVariantId.Contains(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(row.SourceDocumentType) &&
            row.SourceDocumentType.Contains(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(row.SourceDocumentId) &&
            row.SourceDocumentId.Contains(term, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (productSearchMetadata.TryGetValue(row.ProductId, out ProductSearchMetadata? metadata))
        {
            if (!string.IsNullOrWhiteSpace(metadata.Sku) &&
                metadata.Sku.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(metadata.Name) &&
                metadata.Name.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<IReadOnlyDictionary<string, ProductSearchMetadata>> LoadProductSearchMetadataAsync(
        SQLite.SQLiteAsyncConnection connection,
        IReadOnlyCollection<InventoryMovementRow> movementRows)
    {
        HashSet<string> productIds = new(StringComparer.Ordinal);
        foreach (InventoryMovementRow row in movementRows)
        {
            if (!string.IsNullOrWhiteSpace(row.ProductId))
            {
                productIds.Add(row.ProductId);
            }
        }

        if (productIds.Count == 0)
        {
            return EmptyProductSearchMetadata;
        }

        string placeholders = string.Join(", ", productIds.Select(static _ => "?"));
        string sql = $@"SELECT id AS Id, sku AS Sku, name AS Name
                          FROM products
                         WHERE id IN ({placeholders});";
        object[] args = productIds.Cast<object>().ToArray();

        List<ProductSearchLookupRow> rows =
            await connection.QueryAsync<ProductSearchLookupRow>(sql, args).ConfigureAwait(false);

        var result = new Dictionary<string, ProductSearchMetadata>(rows.Count, StringComparer.Ordinal);
        foreach (ProductSearchLookupRow row in rows)
        {
            if (!string.IsNullOrWhiteSpace(row.Id))
            {
                result[row.Id] = new ProductSearchMetadata(row.Sku, row.Name);
            }
        }

        return result;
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

    private sealed class CustomerDisplayNameLookupRow
    {
        public string Id { get; set; } = string.Empty;

        public string DisplayName { get; set; } = string.Empty;
    }

    private sealed class ProductSearchLookupRow
    {
        public string Id { get; set; } = string.Empty;

        public string Sku { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;
    }

    private sealed record ProductSearchMetadata(string Sku, string Name);
}
