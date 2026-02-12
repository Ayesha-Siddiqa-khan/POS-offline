// -----------------------------------------------------------------------------
// File: Data/Rows/ProductRow.cs
// Purpose: SQLite row mapping for the products table.
// Scope: Step 8 product lookup infrastructure.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data.Rows;

/// <summary>
/// SQLite row model for <c>products</c>.
/// </summary>
[Table("products")]
public sealed class ProductRow
{
    /// <summary>
    /// Gets or sets stable product identifier.
    /// </summary>
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets product SKU.
    /// </summary>
    [Column("sku")]
    public string Sku { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets display name.
    /// </summary>
    [Column("name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets category identifier.
    /// </summary>
    [Column("category_id")]
    public string CategoryId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets base price in minor units.
    /// </summary>
    [Column("base_price_minor")]
    public long BasePriceMinor { get; set; }

    /// <summary>
    /// Gets or sets currency code.
    /// </summary>
    [Column("currency_code")]
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional tax code.
    /// </summary>
    [Column("tax_code")]
    public string? TaxCode { get; set; }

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
