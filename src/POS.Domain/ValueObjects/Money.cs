// -----------------------------------------------------------------------------
// File: ValueObjects/Money.cs
// Purpose: Represents currency-safe monetary amounts in minor units.
// Scope: Step 3 pricing and sales calculations without floating-point drift.
// -----------------------------------------------------------------------------

namespace POS.Domain.ValueObjects;

/// <summary>
/// Immutable money value object stored in minor currency units.
/// </summary>
public readonly record struct Money
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Money"/> value object.
    /// </summary>
    /// <param name="minorAmount">Amount in minor units (for example cents).</param>
    /// <param name="currencyCode">ISO-like 3-letter currency code.</param>
    /// <exception cref="ArgumentException">Thrown when currency code is invalid.</exception>
    public Money(long minorAmount, string currencyCode)
    {
        MinorAmount = minorAmount;
        CurrencyCode = NormalizeCurrency(currencyCode);
    }

    /// <summary>
    /// Gets the amount in minor units.
    /// </summary>
    public long MinorAmount { get; }

    /// <summary>
    /// Gets the normalized uppercase currency code.
    /// </summary>
    public string CurrencyCode { get; }

    /// <summary>
    /// Creates a zero-valued money instance for a currency.
    /// </summary>
    /// <param name="currencyCode">Currency code.</param>
    /// <returns>Zero money value.</returns>
    public static Money Zero(string currencyCode) => new(0, currencyCode);

    /// <summary>
    /// Adds another money value using strict currency matching.
    /// </summary>
    /// <param name="other">Value to add.</param>
    /// <returns>Summed money value.</returns>
    /// <exception cref="InvalidOperationException">Thrown when currencies differ.</exception>
    /// <exception cref="OverflowException">Thrown when total exceeds <see cref="long"/> range.</exception>
    public Money Add(Money other)
    {
        EnsureSameCurrency(other);
        long total = checked(MinorAmount + other.MinorAmount);
        return new Money(total, CurrencyCode);
    }

    /// <summary>
    /// Subtracts another money value using strict currency matching.
    /// </summary>
    /// <param name="other">Value to subtract.</param>
    /// <returns>Difference money value.</returns>
    /// <exception cref="InvalidOperationException">Thrown when currencies differ.</exception>
    /// <exception cref="OverflowException">Thrown when result exceeds <see cref="long"/> range.</exception>
    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);
        long total = checked(MinorAmount - other.MinorAmount);
        return new Money(total, CurrencyCode);
    }

    /// <summary>
    /// Multiplies this amount by a non-negative quantity.
    /// </summary>
    /// <param name="quantity">Line-item quantity.</param>
    /// <returns>Scaled money value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when quantity is negative.</exception>
    /// <exception cref="OverflowException">Thrown when result exceeds <see cref="long"/> range.</exception>
    public Money Multiply(int quantity)
    {
        if (quantity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity cannot be negative.");
        }

        long total = checked(MinorAmount * quantity);
        return new Money(total, CurrencyCode);
    }

    /// <summary>
    /// Converts a major-unit decimal amount to minor units.
    /// </summary>
    /// <param name="majorAmount">Major unit amount (for example dollars).</param>
    /// <param name="currencyCode">Currency code.</param>
    /// <param name="minorUnitsPerMajor">Minor units per major unit (default 100).</param>
    /// <returns>Money value in minor units.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when unit scale is invalid.</exception>
    /// <exception cref="OverflowException">Thrown when conversion exceeds <see cref="long"/> range.</exception>
    public static Money FromMajor(decimal majorAmount, string currencyCode, int minorUnitsPerMajor = 100)
    {
        if (minorUnitsPerMajor <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minorUnitsPerMajor), "Unit scale must be greater than zero.");
        }

        // Midpoint rounding away from zero is consistent with retail cash expectations.
        decimal scaled = decimal.Round(majorAmount * minorUnitsPerMajor, 0, MidpointRounding.AwayFromZero);
        long minor = checked((long)scaled);

        return new Money(minor, currencyCode);
    }

    /// <summary>
    /// Converts this amount to major units for display/reporting.
    /// </summary>
    /// <param name="minorUnitsPerMajor">Minor units per major unit (default 100).</param>
    /// <returns>Decimal major-unit value.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when unit scale is invalid.</exception>
    public decimal ToMajor(int minorUnitsPerMajor = 100)
    {
        if (minorUnitsPerMajor <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minorUnitsPerMajor), "Unit scale must be greater than zero.");
        }

        return MinorAmount / (decimal)minorUnitsPerMajor;
    }

    /// <summary>
    /// Ensures money values share the same currency.
    /// </summary>
    /// <param name="other">Comparison value.</param>
    /// <exception cref="InvalidOperationException">Thrown when currencies differ.</exception>
    public void EnsureSameCurrency(Money other)
    {
        if (!CurrencyCode.Equals(other.CurrencyCode, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Currency mismatch. Expected '{CurrencyCode}', received '{other.CurrencyCode}'.");
        }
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