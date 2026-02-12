// -----------------------------------------------------------------------------
// File: Entities/SaleLine.cs
// Purpose: Represents an immutable-like line item snapshot within a sale.
// Scope: Step 3 sales domain modeling.
// -----------------------------------------------------------------------------

using POS.Domain.Common;
using POS.Domain.ValueObjects;

namespace POS.Domain.Entities;

/// <summary>
/// Sale line entity containing product, quantity, and price/tax snapshot values.
/// </summary>
public sealed class SaleLine : EntityBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SaleLine"/> class.
    /// </summary>
    /// <param name="id">Stable line ID.</param>
    /// <param name="lineNumber">Line ordering number.</param>
    /// <param name="productId">Product ID.</param>
    /// <param name="productVariantId">Optional variant ID.</param>
    /// <param name="quantity">Line quantity.</param>
    /// <param name="unitPrice">Unit price snapshot.</param>
    /// <param name="taxRule">Tax rule snapshot.</param>
    /// <param name="createdAtUtc">Optional creation timestamp in UTC.</param>
    public SaleLine(
        string id,
        int lineNumber,
        string productId,
        string? productVariantId,
        int quantity,
        Money unitPrice,
        TaxRule taxRule,
        DateTime? createdAtUtc = null)
        : base(id, createdAtUtc)
    {
        if (lineNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lineNumber), "Line number must be greater than zero.");
        }

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }

        if (unitPrice.MinorAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price cannot be negative.");
        }

        LineNumber = lineNumber;
        ProductId = EnsureRequiredText(productId, nameof(productId));
        ProductVariantId = string.IsNullOrWhiteSpace(productVariantId) ? null : productVariantId.Trim();
        Quantity = quantity;
        UnitPrice = unitPrice;

        TaxCode = taxRule.TaxCode;
        TaxRateBasisPoints = taxRule.RateBasisPoints;
        IsTaxInclusive = taxRule.IsInclusive;

        LineSubtotal = UnitPrice.Multiply(Quantity);
        TaxAmount = taxRule.CalculateTax(LineSubtotal);

        // For inclusive pricing, subtotal already includes tax.
        LineTotal = IsTaxInclusive ? LineSubtotal : LineSubtotal.Add(TaxAmount);
    }

    /// <summary>
    /// Gets the line ordering number.
    /// </summary>
    public int LineNumber { get; }

    /// <summary>
    /// Gets product ID.
    /// </summary>
    public string ProductId { get; }

    /// <summary>
    /// Gets optional product variant ID.
    /// </summary>
    public string? ProductVariantId { get; }

    /// <summary>
    /// Gets quantity.
    /// </summary>
    public int Quantity { get; }

    /// <summary>
    /// Gets unit price snapshot.
    /// </summary>
    public Money UnitPrice { get; }

    /// <summary>
    /// Gets tax code snapshot.
    /// </summary>
    public string TaxCode { get; }

    /// <summary>
    /// Gets tax rate in basis points.
    /// </summary>
    public int TaxRateBasisPoints { get; }

    /// <summary>
    /// Gets a value indicating whether line price is tax inclusive.
    /// </summary>
    public bool IsTaxInclusive { get; }

    /// <summary>
    /// Gets line subtotal amount.
    /// </summary>
    public Money LineSubtotal { get; }

    /// <summary>
    /// Gets line tax amount.
    /// </summary>
    public Money TaxAmount { get; }

    /// <summary>
    /// Gets line total amount.
    /// </summary>
    public Money LineTotal { get; }
}