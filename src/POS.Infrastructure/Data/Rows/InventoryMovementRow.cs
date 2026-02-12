// -----------------------------------------------------------------------------
// File: Data/Rows/InventoryMovementRow.cs
// Purpose: SQLite row mapping for the inventory_movements table.
// Scope: Step 9 inventory infrastructure.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data.Rows;

/// <summary>
/// SQLite row model for <c>inventory_movements</c>.
/// </summary>
[Table("inventory_movements")]
public sealed class InventoryMovementRow
{
    /// <summary>
    /// Gets or sets stable movement identifier.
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
    /// Gets or sets movement type enum value.
    /// </summary>
    [Column("movement_type")]
    public int MovementType { get; set; }

    /// <summary>
    /// Gets or sets signed quantity delta.
    /// </summary>
    [Column("quantity_delta")]
    public int QuantityDelta { get; set; }

    /// <summary>
    /// Gets or sets optional adjustment reason code.
    /// </summary>
    [Column("reason_code")]
    public string? ReasonCode { get; set; }

    /// <summary>
    /// Gets or sets optional source document type.
    /// </summary>
    [Column("source_document_type")]
    public string? SourceDocumentType { get; set; }

    /// <summary>
    /// Gets or sets optional source document identifier.
    /// </summary>
    [Column("source_document_id")]
    public string? SourceDocumentId { get; set; }

    /// <summary>
    /// Gets or sets movement occurrence timestamp (UTC, round-trip string).
    /// </summary>
    [Column("occurred_at_utc")]
    public string OccurredAtUtc { get; set; } = string.Empty;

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
