// -----------------------------------------------------------------------------
// File: Services/ProductService.cs
// Purpose: SQLite-backed product/variant/barcode lookup service.
// Scope: Step 8 product lookup infrastructure.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Application.Abstractions;
using POS.Domain.Entities;
using POS.Domain.ValueObjects;
using POS.Infrastructure.Data;
using POS.Infrastructure.Data.Rows;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides product lookups for barcode scan, SKU match, and text search.
/// </summary>
public sealed class ProductService : IProductService
{
    private readonly ISqliteConnectionFactory _connectionFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProductService"/> class.
    /// </summary>
    /// <param name="connectionFactory">SQLite connection factory.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="connectionFactory"/> is <see langword="null"/>.</exception>
    public ProductService(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    /// <inheritdoc />
    public async Task<ProductLookupResult?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        string normalizedBarcode = EnsureRequired(barcode, nameof(barcode));
        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);

        List<ProductBarcodeRow> barcodeRows = await connection.QueryAsync<ProductBarcodeRow>(
            @"SELECT *
                FROM product_barcodes
               WHERE barcode = ?
               LIMIT 1;",
            normalizedBarcode).ConfigureAwait(false);

        ProductBarcodeRow? barcodeRow = barcodeRows.Count > 0 ? barcodeRows[0] : null;
        if (barcodeRow is null)
        {
            return null;
        }

        Product? product = await LoadActiveProductByIdAsync(connection, barcodeRow.ProductId).ConfigureAwait(false);
        if (product is null)
        {
            return null;
        }

        ProductVariant? variant = null;
        if (!string.IsNullOrWhiteSpace(barcodeRow.ProductVariantId))
        {
            variant = await LoadActiveVariantByIdAsync(connection, barcodeRow.ProductVariantId!, product.BasePrice.CurrencyCode)
                .ConfigureAwait(false);
        }

        Money effectivePrice = variant?.ResolvePrice(product.BasePrice) ?? product.BasePrice;
        return new ProductLookupResult(product, variant, effectivePrice, normalizedBarcode);
    }

    /// <inheritdoc />
    public async Task<ProductLookupResult?> FindBySkuAsync(string sku, CancellationToken cancellationToken = default)
    {
        string normalizedSku = EnsureRequired(sku, nameof(sku));
        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);

        List<ProductRow> productRows = await connection.QueryAsync<ProductRow>(
            @"SELECT *
                FROM products
               WHERE lower(sku) = lower(?)
                 AND is_active = 1
               LIMIT 1;",
            normalizedSku).ConfigureAwait(false);

        ProductRow? productRow = productRows.Count > 0 ? productRows[0] : null;
        if (productRow is not null)
        {
            Product product = MapProduct(productRow);
            return new ProductLookupResult(product, null, product.BasePrice, null);
        }

        List<ProductVariantRow> variantRows = await connection.QueryAsync<ProductVariantRow>(
            @"SELECT *
                FROM product_variants
               WHERE lower(sku) = lower(?)
                 AND is_active = 1
               LIMIT 1;",
            normalizedSku).ConfigureAwait(false);

        ProductVariantRow? variantRow = variantRows.Count > 0 ? variantRows[0] : null;
        if (variantRow is null)
        {
            return null;
        }

        Product? parentProduct = await LoadActiveProductByIdAsync(connection, variantRow.ProductId).ConfigureAwait(false);
        if (parentProduct is null)
        {
            return null;
        }

        ProductVariant variant = MapVariant(variantRow, parentProduct.BasePrice.CurrencyCode);
        Money effectivePrice = variant.ResolvePrice(parentProduct.BasePrice);
        return new ProductLookupResult(parentProduct, variant, effectivePrice, null);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProductLookupResult>> SearchAsync(
        string query,
        int take = 25,
        CancellationToken cancellationToken = default)
    {
        string normalizedQuery = EnsureRequired(query, nameof(query));
        int safeTake = Math.Clamp(take, 1, 100);
        string likeQuery = $"%{normalizedQuery}%";

        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        List<ProductRow> rows = await connection.QueryAsync<ProductRow>(
            @"SELECT *
                FROM products
               WHERE is_active = 1
                 AND (lower(name) LIKE lower(?) OR lower(sku) LIKE lower(?))
               ORDER BY name ASC
               LIMIT ?;",
            likeQuery,
            likeQuery,
            safeTake).ConfigureAwait(false);

        List<ProductLookupResult> results = new(rows.Count);
        foreach (ProductRow row in rows)
        {
            Product product = MapProduct(row);
            results.Add(new ProductLookupResult(product, null, product.BasePrice, null));
        }

        return results;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProductVariant>> GetVariantsAsync(
        string productId,
        CancellationToken cancellationToken = default)
    {
        string normalizedProductId = EnsureRequired(productId, nameof(productId));
        var connection = await _connectionFactory.GetConnectionAsync(cancellationToken).ConfigureAwait(false);

        List<ProductRow> productRows = await connection.QueryAsync<ProductRow>(
            @"SELECT *
                FROM products
               WHERE id = ?
                 AND is_active = 1
               LIMIT 1;",
            normalizedProductId).ConfigureAwait(false);

        ProductRow? productRow = productRows.Count > 0 ? productRows[0] : null;
        if (productRow is null)
        {
            return Array.Empty<ProductVariant>();
        }

        string productCurrency = productRow.CurrencyCode;
        List<ProductVariantRow> variantRows = await connection.QueryAsync<ProductVariantRow>(
            @"SELECT *
                FROM product_variants
               WHERE product_id = ?
                 AND is_active = 1
               ORDER BY sku ASC;",
            normalizedProductId).ConfigureAwait(false);

        List<ProductVariant> variants = new(variantRows.Count);
        foreach (ProductVariantRow row in variantRows)
        {
            variants.Add(MapVariant(row, productCurrency));
        }

        return variants;
    }

    private static Product MapProduct(ProductRow row)
    {
        DateTime createdAt = ParseUtc(row.CreatedAtUtc);
        return new Product(
            row.Id,
            row.Sku,
            row.Name,
            row.CategoryId,
            new Money(row.BasePriceMinor, row.CurrencyCode),
            row.TaxCode,
            row.IsActive == 1,
            createdAt);
    }

    private static ProductVariant MapVariant(ProductVariantRow row, string productCurrencyCode)
    {
        Money? priceOverride = null;
        if (row.PriceOverrideMinor.HasValue)
        {
            string currency = string.IsNullOrWhiteSpace(row.CurrencyCode)
                ? productCurrencyCode
                : row.CurrencyCode!;

            priceOverride = new Money(row.PriceOverrideMinor.Value, currency);
        }

        DateTime createdAt = ParseUtc(row.CreatedAtUtc);
        return new ProductVariant(
            row.Id,
            row.ProductId,
            row.Sku,
            row.Attribute1Name,
            row.Attribute1Value,
            row.Attribute2Name,
            row.Attribute2Value,
            priceOverride,
            row.IsActive == 1,
            createdAt);
    }

    private static DateTime ParseUtc(string value)
    {
        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
        {
            return parsed.Kind == DateTimeKind.Utc ? parsed : parsed.ToUniversalTime();
        }

        return DateTime.UtcNow;
    }

    private static string EnsureRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        return value.Trim();
    }

    private static async Task<Product?> LoadActiveProductByIdAsync(SQLite.SQLiteAsyncConnection connection, string productId)
    {
        List<ProductRow> productRows = await connection.QueryAsync<ProductRow>(
            @"SELECT *
                FROM products
               WHERE id = ?
                 AND is_active = 1
               LIMIT 1;",
            productId).ConfigureAwait(false);

        ProductRow? productRow = productRows.Count > 0 ? productRows[0] : null;
        return productRow is null ? null : MapProduct(productRow);
    }

    private static async Task<ProductVariant?> LoadActiveVariantByIdAsync(
        SQLite.SQLiteAsyncConnection connection,
        string variantId,
        string productCurrencyCode)
    {
        List<ProductVariantRow> variantRows = await connection.QueryAsync<ProductVariantRow>(
            @"SELECT *
                FROM product_variants
               WHERE id = ?
                 AND is_active = 1
               LIMIT 1;",
            variantId).ConfigureAwait(false);

        ProductVariantRow? variantRow = variantRows.Count > 0 ? variantRows[0] : null;
        return variantRow is null ? null : MapVariant(variantRow, productCurrencyCode);
    }
}
