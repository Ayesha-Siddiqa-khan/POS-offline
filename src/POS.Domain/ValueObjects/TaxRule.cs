// -----------------------------------------------------------------------------
// File: ValueObjects/TaxRule.cs
// Purpose: Encapsulates tax behavior for line and cart calculations.
// Scope: Step 3 tax modeling for inclusive/exclusive retail tax scenarios.
// -----------------------------------------------------------------------------

namespace POS.Domain.ValueObjects;

/// <summary>
/// Immutable tax rule represented in basis points (1% = 100 bps).
/// </summary>
public sealed class TaxRule
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TaxRule"/> class.
    /// </summary>
    /// <param name="taxCode">Business-facing tax code.</param>
    /// <param name="rateBasisPoints">Tax rate in basis points.</param>
    /// <param name="isInclusive">True when prices include tax.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="taxCode"/> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="rateBasisPoints"/> is invalid.</exception>
    public TaxRule(string taxCode, int rateBasisPoints, bool isInclusive)
    {
        if (string.IsNullOrWhiteSpace(taxCode))
        {
            throw new ArgumentException("Tax code is required.", nameof(taxCode));
        }

        if (rateBasisPoints < 0 || rateBasisPoints > 100_000)
        {
            throw new ArgumentOutOfRangeException(nameof(rateBasisPoints), "Rate must be between 0 and 100000 basis points.");
        }

        TaxCode = taxCode.Trim();
        RateBasisPoints = rateBasisPoints;
        IsInclusive = isInclusive;
    }

    /// <summary>
    /// Gets the tax code.
    /// </summary>
    public string TaxCode { get; }

    /// <summary>
    /// Gets the tax rate in basis points.
    /// </summary>
    public int RateBasisPoints { get; }

    /// <summary>
    /// Gets a value indicating whether price values are tax-inclusive.
    /// </summary>
    public bool IsInclusive { get; }

    /// <summary>
    /// Calculates the tax amount from the supplied value.
    /// </summary>
    /// <param name="taxableAmount">Taxable amount.</param>
    /// <returns>Tax portion for the same currency.</returns>
    public Money CalculateTax(Money taxableAmount)
    {
        if (RateBasisPoints == 0 || taxableAmount.MinorAmount == 0)
        {
            return Money.Zero(taxableAmount.CurrencyCode);
        }

        long taxMinor;
        if (IsInclusive)
        {
            // Inclusive tax back-calculation: tax = gross * rate / (10000 + rate).
            decimal numerator = taxableAmount.MinorAmount * (decimal)RateBasisPoints;
            decimal denominator = 10_000m + RateBasisPoints;
            taxMinor = checked((long)decimal.Round(numerator / denominator, 0, MidpointRounding.AwayFromZero));
        }
        else
        {
            decimal tax = taxableAmount.MinorAmount * (decimal)RateBasisPoints / 10_000m;
            taxMinor = checked((long)decimal.Round(tax, 0, MidpointRounding.AwayFromZero));
        }

        return new Money(taxMinor, taxableAmount.CurrencyCode);
    }

    /// <summary>
    /// Calculates gross amount for net input using this tax rule.
    /// </summary>
    /// <param name="netAmount">Net amount before tax.</param>
    /// <returns>Gross amount.</returns>
    public Money CalculateGross(Money netAmount)
    {
        if (IsInclusive)
        {
            return netAmount;
        }

        return netAmount.Add(CalculateTax(netAmount));
    }
}