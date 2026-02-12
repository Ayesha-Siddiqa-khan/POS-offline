// -----------------------------------------------------------------------------
// File: Abstractions/IInventoryService.cs
// Purpose: Declares inventory movement and stock query contracts.
// Scope: Step 4 service contract skeletons.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;

namespace POS.Application.Abstractions;

/// <summary>
/// Provides inventory movement and stock-balance operations.
/// </summary>
public interface IInventoryService
{
    /// <summary>
    /// Records an immutable inventory movement.
    /// </summary>
    /// <param name="movement">Movement payload.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A task that completes when movement is persisted.</returns>
    Task RecordMovementAsync(InventoryMovement movement, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets on-hand stock for a specific product/variant in a branch.
    /// </summary>
    /// <param name="branchId">Branch identifier.</param>
    /// <param name="productId">Product identifier.</param>
    /// <param name="productVariantId">Optional variant identifier.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Calculated on-hand quantity.</returns>
    Task<int> GetOnHandAsync(
        string branchId,
        string productId,
        string? productVariantId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets movement history for a branch and date range.
    /// </summary>
    /// <param name="branchId">Branch identifier.</param>
    /// <param name="fromUtc">Start timestamp (UTC).</param>
    /// <param name="toUtc">End timestamp (UTC).</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Inventory movement records.</returns>
    Task<IReadOnlyList<InventoryMovement>> GetMovementsAsync(
        string branchId,
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);
}