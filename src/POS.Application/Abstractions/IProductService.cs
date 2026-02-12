// -----------------------------------------------------------------------------
// File: Abstractions/IProductService.cs
// Purpose: Declares catalog lookup and pricing-resolution contracts.
// Scope: Step 4 service contract skeletons.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;
using POS.Domain.ValueObjects;

namespace POS.Application.Abstractions;

/// <summary>
/// Provides product and variant retrieval operations.
/// </summary>
public interface IProductService
{
    /// <summary>
    /// Finds a product using a scanned barcode.
    /// </summary>
    /// <param name="barcode">Barcode value to match.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A product lookup result, or <see langword="null"/> when no match exists.</returns>
    Task<ProductLookupResult?> FindByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Finds a product by SKU.
    /// </summary>
    /// <param name="sku">SKU value to match.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A product lookup result, or <see langword="null"/> when no match exists.</returns>
    Task<ProductLookupResult?> FindBySkuAsync(string sku, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches products by query text.
    /// </summary>
    /// <param name="query">Search text.</param>
    /// <param name="take">Maximum number of records to return.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Matching product results.</returns>
    Task<IReadOnlyList<ProductLookupResult>> SearchAsync(string query, int take = 25, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets active variants for a product.
    /// </summary>
    /// <param name="productId">Product identifier.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Product variants associated with the product.</returns>
    Task<IReadOnlyList<ProductVariant>> GetVariantsAsync(string productId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents lookup output for product/variant resolution.
/// </summary>
/// <param name="Product">Resolved product entity.</param>
/// <param name="Variant">Resolved variant entity, when applicable.</param>
/// <param name="EffectiveUnitPrice">Calculated unit price to use in cart lines.</param>
/// <param name="MatchedBarcode">Matched barcode value when lookup originated from barcode scan.</param>
public sealed record ProductLookupResult(Product Product, ProductVariant? Variant, Money EffectiveUnitPrice, string? MatchedBarcode);