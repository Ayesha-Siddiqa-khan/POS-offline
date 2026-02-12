// -----------------------------------------------------------------------------
// File: Data/Rows/PaymentRow.cs
// Purpose: SQLite row mapping for the payments table.
// Scope: Step 10 sales infrastructure.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data.Rows;

/// <summary>
/// SQLite row model for <c>payments</c>.
/// </summary>
[Table("payments")]
public sealed class PaymentRow
{
    /// <summary>
    /// Gets or sets stable payment identifier.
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
    /// Gets or sets payment method enum value.
    /// </summary>
    [Column("method")]
    public int Method { get; set; }

    /// <summary>
    /// Gets or sets amount in minor units.
    /// </summary>
    [Column("amount_minor")]
    public long AmountMinor { get; set; }

    /// <summary>
    /// Gets or sets currency code.
    /// </summary>
    [Column("currency_code")]
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional payment reference.
    /// </summary>
    [Column("reference")]
    public string? Reference { get; set; }

    /// <summary>
    /// Gets or sets payment timestamp (UTC, round-trip string).
    /// </summary>
    [Column("paid_at_utc")]
    public string PaidAtUtc { get; set; } = string.Empty;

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
