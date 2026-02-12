// -----------------------------------------------------------------------------
// File: Data/Rows/ProductVariantRow.cs
// Purpose: SQLite row mapping for the product_variants table.
// Scope: Step 8 product lookup infrastructure.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data.Rows;

/// <summary>
/// SQLite row model for <c>product_variants</c>.
/// </summary>
[Table("product_variants")]
public sealed class ProductVariantRow
{
    /// <summary>
    /// Gets or sets stable variant identifier.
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
    /// Gets or sets variant SKU.
    /// </summary>
    [Column("sku")]
    public string Sku { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional first attribute name.
    /// </summary>
    [Column("attribute1_name")]
    public string? Attribute1Name { get; set; }

    /// <summary>
    /// Gets or sets optional first attribute value.
    /// </summary>
    [Column("attribute1_value")]
    public string? Attribute1Value { get; set; }

    /// <summary>
    /// Gets or sets optional second attribute name.
    /// </summary>
    [Column("attribute2_name")]
    public string? Attribute2Name { get; set; }

    /// <summary>
    /// Gets or sets optional second attribute value.
    /// </summary>
    [Column("attribute2_value")]
    public string? Attribute2Value { get; set; }

    /// <summary>
    /// Gets or sets optional price override in minor units.
    /// </summary>
    [Column("price_override_minor")]
    public long? PriceOverrideMinor { get; set; }

    /// <summary>
    /// Gets or sets optional override currency code.
    /// </summary>
    [Column("currency_code")]
    public string? CurrencyCode { get; set; }

    /// <summary>
    /// Gets or sets active state flag.
    /// </summary>
    [Column("is_active")]
    public int IsActive { get; set; }

    /// <summary>
    /// Gets or sets created timestamp (UTC, round-trip string).
    /// </summary>
    [Column("created_at_utc")]
    public string CreatedAtUtc { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets updated timestamp (UTC, round-trip string).
    /// </summary>
    [Column("updated_at_utc")]
    public string UpdatedAtUtc { get; set; } = string.Empty;
}
