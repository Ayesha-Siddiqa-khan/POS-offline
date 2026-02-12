// -----------------------------------------------------------------------------
// File: Abstractions/ICartService.cs
// Purpose: Declares in-progress cart state operations for POS checkout.
// Scope: Step 4 service contract skeletons.
// -----------------------------------------------------------------------------

using POS.Domain.ValueObjects;

namespace POS.Application.Abstractions;

/// <summary>
/// Provides operations to mutate and inspect the active cart.
/// </summary>
public interface ICartService
{
    /// <summary>
    /// Gets the latest cart snapshot.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Current cart snapshot.</returns>
    Task<CartSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a line to the active cart.
    /// </summary>
    /// <param name="line">Line data to add.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Updated cart snapshot.</returns>
    Task<CartSnapshot> AddLineAsync(CartLineInput line, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates quantity for an existing line.
    /// </summary>
    /// <param name="lineId">Line identifier.</param>
    /// <param name="quantity">New quantity.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Updated cart snapshot.</returns>
    Task<CartSnapshot> UpdateLineQuantityAsync(string lineId, int quantity, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a line from the active cart.
    /// </summary>
    /// <param name="lineId">Line identifier.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Updated cart snapshot.</returns>
    Task<CartSnapshot> RemoveLineAsync(string lineId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears all lines from the active cart.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A task that completes when the cart is cleared.</returns>
    Task ClearAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Input payload for adding a line into a cart.
/// </summary>
/// <param name="ProductId">Product ID.</param>
/// <param name="ProductVariantId">Optional variant ID.</param>
/// <param name="Quantity">Line quantity.</param>
/// <param name="UnitPrice">Unit price in minor units.</param>
/// <param name="TaxCode">Tax code.</param>
/// <param name="TaxRateBasisPoints">Tax rate basis points.</param>
/// <param name="IsTaxInclusive">Indicates whether unit price is tax inclusive.</param>
public sealed record CartLineInput(
    string ProductId,
    string? ProductVariantId,
    int Quantity,
    Money UnitPrice,
    string TaxCode,
    int TaxRateBasisPoints,
    bool IsTaxInclusive);

/// <summary>
/// Immutable representation of current cart state.
/// </summary>
/// <param name="Lines">Current cart lines.</param>
/// <param name="Subtotal">Subtotal amount.</param>
/// <param name="TaxTotal">Tax total amount.</param>
/// <param name="GrandTotal">Grand total amount.</param>
/// <param name="ItemCount">Total quantity across all lines.</param>
public sealed record CartSnapshot(
    IReadOnlyList<CartLineSnapshot> Lines,
    Money Subtotal,
    Money TaxTotal,
    Money GrandTotal,
    int ItemCount);

/// <summary>
/// Immutable representation of a cart line.
/// </summary>
/// <param name="LineId">Line identifier.</param>
/// <param name="ProductId">Product ID.</param>
/// <param name="ProductVariantId">Optional variant ID.</param>
/// <param name="Quantity">Line quantity.</param>
/// <param name="UnitPrice">Unit price snapshot.</param>
/// <param name="LineSubtotal">Line subtotal.</param>
/// <param name="LineTax">Line tax amount.</param>
/// <param name="LineTotal">Line total amount.</param>
public sealed record CartLineSnapshot(
    string LineId,
    string ProductId,
    string? ProductVariantId,
    int Quantity,
    Money UnitPrice,
    Money LineSubtotal,
    Money LineTax,
    Money LineTotal);