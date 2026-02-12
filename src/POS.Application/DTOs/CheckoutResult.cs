// -----------------------------------------------------------------------------
// File: DTOs/CheckoutResult.cs
// Purpose: Defines checkout completion output payload.
// Scope: Step 4 DTO skeletons.
// -----------------------------------------------------------------------------

using POS.Domain.Enums;

namespace POS.Application.DTOs;

/// <summary>
/// Result payload returned after checkout finalization.
/// </summary>
public sealed class CheckoutResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CheckoutResult"/> class.
    /// </summary>
    /// <param name="saleId">Finalized sale identifier.</param>
    /// <param name="status">Final sale status.</param>
    /// <param name="currencyCode">Currency code.</param>
    /// <param name="subtotalMinor">Subtotal in minor units.</param>
    /// <param name="taxMinor">Tax in minor units.</param>
    /// <param name="totalMinor">Total in minor units.</param>
    /// <param name="paidMinor">Paid amount in minor units.</param>
    /// <param name="changeDueMinor">Change due in minor units.</param>
    /// <param name="completedAtUtc">Completion timestamp (UTC).</param>
    /// <param name="paymentIds">Persisted payment identifiers.</param>
    public CheckoutResult(
        string saleId,
        SaleStatus status,
        string currencyCode,
        long subtotalMinor,
        long taxMinor,
        long totalMinor,
        long paidMinor,
        long changeDueMinor,
        DateTime completedAtUtc,
        IReadOnlyCollection<string> paymentIds)
    {
        if (string.IsNullOrWhiteSpace(saleId))
        {
            throw new ArgumentException("Sale ID is required.", nameof(saleId));
        }

        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            throw new ArgumentException("Currency code is required.", nameof(currencyCode));
        }

        if (totalMinor < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalMinor), "Total cannot be negative.");
        }

        if (paidMinor < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(paidMinor), "Paid amount cannot be negative.");
        }

        if (completedAtUtc.Kind == DateTimeKind.Unspecified)
        {
            throw new ArgumentOutOfRangeException(nameof(completedAtUtc), "Completion timestamp kind must be UTC or Local.");
        }

        SaleId = saleId.Trim();
        Status = status;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        SubtotalMinor = subtotalMinor;
        TaxMinor = taxMinor;
        TotalMinor = totalMinor;
        PaidMinor = paidMinor;
        ChangeDueMinor = changeDueMinor;
        CompletedAtUtc = completedAtUtc.Kind == DateTimeKind.Utc ? completedAtUtc : completedAtUtc.ToUniversalTime();
        PaymentIds = paymentIds ?? throw new ArgumentNullException(nameof(paymentIds));
    }

    /// <summary>
    /// Gets finalized sale ID.
    /// </summary>
    public string SaleId { get; }

    /// <summary>
    /// Gets finalized sale status.
    /// </summary>
    public SaleStatus Status { get; }

    /// <summary>
    /// Gets currency code.
    /// </summary>
    public string CurrencyCode { get; }

    /// <summary>
    /// Gets subtotal in minor units.
    /// </summary>
    public long SubtotalMinor { get; }

    /// <summary>
    /// Gets tax amount in minor units.
    /// </summary>
    public long TaxMinor { get; }

    /// <summary>
    /// Gets total amount in minor units.
    /// </summary>
    public long TotalMinor { get; }

    /// <summary>
    /// Gets paid amount in minor units.
    /// </summary>
    public long PaidMinor { get; }

    /// <summary>
    /// Gets change due in minor units.
    /// </summary>
    public long ChangeDueMinor { get; }

    /// <summary>
    /// Gets completion timestamp in UTC.
    /// </summary>
    public DateTime CompletedAtUtc { get; }

    /// <summary>
    /// Gets persisted payment IDs.
    /// </summary>
    public IReadOnlyCollection<string> PaymentIds { get; }
}