// -----------------------------------------------------------------------------
// File: Data/Rows/SaleLineRow.cs
// Purpose: SQLite row mapping for the sale_lines table.
// Scope: Step 10 sales infrastructure.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data.Rows;

/// <summary>
/// SQLite row model for <c>sale_lines</c>.
/// </summary>
[Table("sale_lines")]
public sealed class SaleLineRow
{
    /// <summary>
    /// Gets or sets stable line identifier.
    /// </summary>
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets parent sale identifier.
    /// </summary>
    [Column("sale_id")]
    public string SaleId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets line number.
    /// </summary>
    [Column("line_number")]
    public int LineNumber { get; set; }

    /// <summary>
    /// Gets or sets product identifier.
    /// </summary>
    [Column("product_id")]
    public string ProductId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional product variant identifier.
    /// </summary>
    [Column("product_variant_id")]
    public string? ProductVariantId { get; set; }

    /// <summary>
    /// Gets or sets quantity.
    /// </summary>
    [Column("quantity")]
    public int Quantity { get; set; }

    /// <summary>
    /// Gets or sets unit price in minor units.
    /// </summary>
    [Column("unit_price_minor")]
    public long UnitPriceMinor { get; set; }

    /// <summary>
    /// Gets or sets tax code.
    /// </summary>
    [Column("tax_code")]
    public string TaxCode { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets tax rate in basis points.
    /// </summary>
    [Column("tax_rate_basis_points")]
    public int TaxRateBasisPoints { get; set; }

    /// <summary>
    /// Gets or sets tax-inclusive flag.
    /// </summary>
    [Column("is_tax_inclusive")]
    public int IsTaxInclusive { get; set; }

    /// <summary>
    /// Gets or sets line subtotal in minor units.
    /// </summary>
    [Column("line_subtotal_minor")]
    public long LineSubtotalMinor { get; set; }

    /// <summary>
    /// Gets or sets line tax amount in minor units.
    /// </summary>
    [Column("tax_amount_minor")]
    public long TaxAmountMinor { get; set; }

    /// <summary>
    /// Gets or sets line total in minor units.
    /// </summary>
    [Column("line_total_minor")]
    public long LineTotalMinor { get; set; }

    /// <summary>
    /// Gets or sets line currency code.
    /// </summary>
    [Column("currency_code")]
    public string CurrencyCode { get; set; } = string.Empty;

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
