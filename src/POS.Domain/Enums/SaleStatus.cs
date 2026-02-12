// -----------------------------------------------------------------------------
// File: Enums/SaleStatus.cs
// Purpose: Defines lifecycle states for a sale transaction.
// Scope: Step 3 sales domain modeling.
// -----------------------------------------------------------------------------

namespace POS.Domain.Enums;

/// <summary>
/// Represents the lifecycle state of a sale record.
/// </summary>
public enum SaleStatus
{
    /// <summary>
    /// Sale is still being built and can be edited.
    /// </summary>
    Draft = 1,

    /// <summary>
    /// Sale was finalized successfully.
    /// </summary>
    Completed = 2,

    /// <summary>
    /// Sale was voided according to policy.
    /// </summary>
    Voided = 3,

    /// <summary>
    /// Sale has one or more refunds but not fully refunded.
    /// </summary>
    RefundedPartially = 4,

    /// <summary>
    /// Sale has been fully refunded.
    /// </summary>
    RefundedFully = 5
}