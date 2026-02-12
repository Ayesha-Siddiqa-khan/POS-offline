// -----------------------------------------------------------------------------
// File: Abstractions/ISalesService.cs
// Purpose: Declares sale-transaction lifecycle contracts.
// Scope: Step 4 service contract skeletons.
// -----------------------------------------------------------------------------

using POS.Application.DTOs;
using POS.Domain.Entities;

namespace POS.Application.Abstractions;

/// <summary>
/// Provides operations for creating, finalizing, and managing sales.
/// </summary>
public interface ISalesService
{
    /// <summary>
    /// Creates a new draft sale.
    /// </summary>
    /// <param name="branchId">Branch identifier.</param>
    /// <param name="registerId">Register identifier.</param>
    /// <param name="cashierUserId">Cashier identifier.</param>
    /// <param name="currencyCode">Currency code.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Newly created draft sale aggregate.</returns>
    Task<Sale> CreateDraftAsync(
        string branchId,
        string registerId,
        string cashierUserId,
        string currencyCode,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Finalizes a sale from checkout request payload.
    /// </summary>
    /// <param name="request">Checkout request payload.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Checkout result snapshot.</returns>
    Task<CheckoutResult> FinalizeAsync(CheckoutRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a sale by identifier.
    /// </summary>
    /// <param name="saleId">Sale identifier.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>The sale aggregate, or <see langword="null"/> when not found.</returns>
    Task<Sale?> GetByIdAsync(string saleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Voids a completed sale.
    /// </summary>
    /// <param name="saleId">Sale identifier.</param>
    /// <param name="managerApprovalUserId">Manager user ID approving the privileged action.</param>
    /// <param name="currentUtc">Current timestamp for same-day policy validation.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A task that completes when void operation finishes.</returns>
    Task VoidAsync(
        string saleId,
        string managerApprovalUserId,
        DateTime currentUtc,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates sale refund status.
    /// </summary>
    /// <param name="saleId">Sale identifier.</param>
    /// <param name="isFullyRefunded">True for full refund status; otherwise partial.</param>
    /// <param name="managerApprovalUserId">Manager user ID approving the privileged action.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A task that completes when refund status update finishes.</returns>
    Task MarkRefundedAsync(
        string saleId,
        bool isFullyRefunded,
        string managerApprovalUserId,
        CancellationToken cancellationToken = default);
}
