// -----------------------------------------------------------------------------
// File: Data/Rows/SaleRow.cs
// Purpose: SQLite row mapping for the sales table.
// Scope: Step 10 sales infrastructure.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data.Rows;

/// <summary>
/// SQLite row model for <c>sales</c>.
/// </summary>
[Table("sales")]
public sealed class SaleRow
{
    /// <summary>
    /// Gets or sets stable sale identifier.
    /// </summary>
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets branch identifier.
    /// </summary>
    [Column("branch_id")]
    public string BranchId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets register identifier.
    /// </summary>
    [Column("register_id")]
    public string RegisterId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets cashier user identifier.
    /// </summary>
    [Column("cashier_user_id")]
    public string CashierUserId { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional customer identifier.
    /// </summary>
    [Column("customer_id")]
    public string? CustomerId { get; set; }

    /// <summary>
    /// Gets or sets currency code.
    /// </summary>
    [Column("currency_code")]
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets sale status enum value.
    /// </summary>
    [Column("status")]
    public int Status { get; set; }

    /// <summary>
    /// Gets or sets subtotal in minor units.
    /// </summary>
    [Column("subtotal_minor")]
    public long SubtotalMinor { get; set; }

    /// <summary>
    /// Gets or sets tax total in minor units.
    /// </summary>
    [Column("tax_total_minor")]
    public long TaxTotalMinor { get; set; }

    /// <summary>
    /// Gets or sets total in minor units.
    /// </summary>
    [Column("total_minor")]
    public long TotalMinor { get; set; }

    /// <summary>
    /// Gets or sets paid total in minor units.
    /// </summary>
    [Column("paid_total_minor")]
    public long PaidTotalMinor { get; set; }

    /// <summary>
    /// Gets or sets completed timestamp (UTC, round-trip string).
    /// </summary>
    [Column("completed_at_utc")]
    public string? CompletedAtUtc { get; set; }

    /// <summary>
    /// Gets or sets voided timestamp (UTC, round-trip string).
    /// </summary>
    [Column("voided_at_utc")]
    public string? VoidedAtUtc { get; set; }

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
