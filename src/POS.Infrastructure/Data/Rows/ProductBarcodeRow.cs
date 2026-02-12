// -----------------------------------------------------------------------------
// File: Data/Rows/ProductBarcodeRow.cs
// Purpose: SQLite row mapping for the product_barcodes table.
// Scope: Step 8 product lookup infrastructure.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data.Rows;

/// <summary>
/// SQLite row model for <c>product_barcodes</c>.
/// </summary>
[Table("product_barcodes")]
public sealed class ProductBarcodeRow
{
    /// <summary>
    /// Gets or sets stable barcode row identifier.
    /// </summary>
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets parent product identifier.
    /// </summary>
    [Column("product_id")]
    public string ProductId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional product variant identifier.
    /// </summary>
    [Column("product_variant_id")]
    public string? ProductVariantId { get; set; }

    /// <summary>
    /// Gets or sets barcode value.
    /// </summary>
    [Column("barcode")]
    public string Barcode { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets flag indicating whether barcode is primary.
    /// </summary>
    [Column("is_primary")]
    public int IsPrimary { get; set; }

    /// <summary>
    /// Gets or sets created timestamp (UTC, round-trip string).
    /// </summary>
    [Column("created_at_utc")]
    public string CreatedAtUtc { get; set; } = string.Empty;
}
