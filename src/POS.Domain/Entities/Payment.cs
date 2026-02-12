// -----------------------------------------------------------------------------
// File: Entities/Payment.cs
// Purpose: Represents a payment entry attached to a sale.
// Scope: Step 3 payment domain modeling.
// -----------------------------------------------------------------------------

using POS.Domain.Common;
using POS.Domain.Enums;
using POS.Domain.ValueObjects;

namespace POS.Domain.Entities;

/// <summary>
/// Payment entity for cash or manual-card tenders.
/// </summary>
public sealed class Payment : EntityBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Payment"/> class.
    /// </summary>
    /// <param name="id">Stable payment ID.</param>
    /// <param name="saleId">Parent sale ID.</param>
    /// <param name="method">Payment method.</param>
    /// <param name="amount">Payment amount.</param>
    /// <param name="reference">Optional method reference (required for manual card).</param>
    /// <param name="paidAtUtc">Optional paid timestamp in UTC.</param>
    public Payment(
        string id,
        string saleId,
        PaymentMethod method,
        Money amount,
        string? reference = null,
        DateTime? paidAtUtc = null)
        : base(id, paidAtUtc)
    {
        if (amount.MinorAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "Payment amount must be greater than zero.");
        }

        SaleId = EnsureRequiredText(saleId, nameof(saleId));
        Method = method;
        Amount = amount;
        Reference = NormalizeReference(reference, method);
        PaidAtUtc = CreatedAtUtc;
    }

    /// <summary>
    /// Gets parent sale ID.
    /// </summary>
    public string SaleId { get; }

    /// <summary>
    /// Gets payment method.
    /// </summary>
    public PaymentMethod Method { get; }

    /// <summary>
    /// Gets payment amount.
    /// </summary>
    public Money Amount { get; }

    /// <summary>
    /// Gets optional payment reference.
    /// </summary>
    public string? Reference { get; }

    /// <summary>
    /// Gets UTC payment timestamp.
    /// </summary>
    public DateTime PaidAtUtc { get; }

    private static string? NormalizeReference(string? reference, PaymentMethod method)
    {
        string? normalized = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();

        if (method == PaymentMethod.ManualCard && normalized is null)
        {
            throw new ArgumentException("Manual card payments require a reference.", nameof(reference));
        }

        return normalized;
    }
}