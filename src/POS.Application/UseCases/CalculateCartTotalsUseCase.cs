// -----------------------------------------------------------------------------
// File: UseCases/CalculateCartTotalsUseCase.cs
// Purpose: Calculates subtotal/tax/grand-total values from checkout lines.
// Scope: Step 4 use-case skeletons.
// -----------------------------------------------------------------------------

using POS.Application.DTOs;

namespace POS.Application.UseCases;

/// <summary>
/// Calculates cart totals from line inputs.
/// </summary>
public sealed class CalculateCartTotalsUseCase
{
    /// <summary>
    /// Executes cart total calculation from checkout lines.
    /// </summary>
    /// <param name="lines">Line payloads to aggregate.</param>
    /// <param name="currencyCode">Target currency code.</param>
    /// <returns>Calculated totals result.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="lines"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when input contains invalid currency code.</exception>
    public CartTotalsResult Execute(IEnumerable<CheckoutLineRequest> lines, string currencyCode)
    {
        ArgumentNullException.ThrowIfNull(lines);

        string normalizedCurrency = NormalizeCurrency(currencyCode);

        long subtotalMinor = 0;
        long taxMinor = 0;
        long grandTotalMinor = 0;
        int lineCount = 0;
        int itemCount = 0;

        foreach (CheckoutLineRequest line in lines)
        {
            ArgumentNullException.ThrowIfNull(line);

            // checked keeps arithmetic safe under unexpected extreme quantities/prices.
            long lineSubtotalMinor = checked(line.UnitPriceMinor * line.Quantity);
            long lineTaxMinor = CalculateTaxMinor(lineSubtotalMinor, line.TaxRateBasisPoints, line.IsTaxInclusive);
            long lineTotalMinor = line.IsTaxInclusive ? lineSubtotalMinor : checked(lineSubtotalMinor + lineTaxMinor);

            subtotalMinor = checked(subtotalMinor + lineSubtotalMinor);
            taxMinor = checked(taxMinor + lineTaxMinor);
            grandTotalMinor = checked(grandTotalMinor + lineTotalMinor);

            lineCount++;
            itemCount = checked(itemCount + line.Quantity);
        }

        return new CartTotalsResult(
            normalizedCurrency,
            lineCount,
            itemCount,
            subtotalMinor,
            taxMinor,
            grandTotalMinor);
    }

    private static long CalculateTaxMinor(long lineSubtotalMinor, int taxRateBasisPoints, bool isTaxInclusive)
    {
        if (taxRateBasisPoints == 0 || lineSubtotalMinor == 0)
        {
            return 0;
        }

        if (isTaxInclusive)
        {
            decimal numerator = lineSubtotalMinor * (decimal)taxRateBasisPoints;
            decimal denominator = 10_000m + taxRateBasisPoints;
            return checked((long)decimal.Round(numerator / denominator, 0, MidpointRounding.AwayFromZero));
        }

        decimal tax = lineSubtotalMinor * (decimal)taxRateBasisPoints / 10_000m;
        return checked((long)decimal.Round(tax, 0, MidpointRounding.AwayFromZero));
    }

    private static string NormalizeCurrency(string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            throw new ArgumentException("Currency code is required.", nameof(currencyCode));
        }

        string normalized = currencyCode.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || !normalized.All(char.IsLetter))
        {
            throw new ArgumentException("Currency code must be a 3-letter value.", nameof(currencyCode));
        }

        return normalized;
    }
}

/// <summary>
/// Total calculation output for cart/checkout rendering.
/// </summary>
/// <param name="CurrencyCode">Currency code used for totals.</param>
/// <param name="LineCount">Number of lines included.</param>
/// <param name="ItemCount">Total item quantity included.</param>
/// <param name="SubtotalMinor">Subtotal in minor units.</param>
/// <param name="TaxMinor">Tax in minor units.</param>
/// <param name="GrandTotalMinor">Grand total in minor units.</param>
public sealed record CartTotalsResult(
    string CurrencyCode,
    int LineCount,
    int ItemCount,
    long SubtotalMinor,
    long TaxMinor,
    long GrandTotalMinor);