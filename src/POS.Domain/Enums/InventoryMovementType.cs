// -----------------------------------------------------------------------------
// File: Enums/InventoryMovementType.cs
// Purpose: Defines immutable inventory movement categories.
// Scope: Step 3 inventory domain modeling with event-style movement records.
// -----------------------------------------------------------------------------

namespace POS.Domain.Enums;

/// <summary>
/// Types of inventory movements captured by the POS.
/// </summary>
public enum InventoryMovementType
{
    /// <summary>
    /// Stock added from procurement or transfer.
    /// </summary>
    StockIn = 1,

    /// <summary>
    /// Stock manually removed outside a sale.
    /// </summary>
    StockOut = 2,

    /// <summary>
    /// Stock reduced due to completed sale.
    /// </summary>
    SaleOut = 3,

    /// <summary>
    /// Stock restored due to return/refund.
    /// </summary>
    RefundIn = 4,

    /// <summary>
    /// Manual correction movement (positive or negative).
    /// </summary>
    Adjustment = 5,

    /// <summary>
    /// Stock restored because a sale was voided.
    /// </summary>
    VoidReversal = 6
}