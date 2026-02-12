// -----------------------------------------------------------------------------
// File: Domain/MoneyAndTaxRuleTests.cs
// Purpose: Verifies Money and TaxRule value-object behavior and guard clauses.
// Scope: Step 34 domain value-object test coverage for pricing/tax rules.
// -----------------------------------------------------------------------------

using POS.Domain.ValueObjects;
using Xunit;

namespace POS.Tests.Domain;

/// <summary>
/// Tests for <see cref="Money"/> and <see cref="TaxRule"/>.
/// </summary>
public sealed class MoneyAndTaxRuleTests
{
    /// <summary>
    /// Verifies currency code normalization and validation.
    /// </summary>
    [Fact]
    public void MoneyConstructor_WhenCurrencyValidOrInvalid_ShouldNormalizeOrThrow()
    {
        var normalized = new Money(100, " usd ");
        Assert.Equal("USD", normalized.CurrencyCode);

        Assert.Throws<ArgumentException>(() => new Money(100, "US"));
        Assert.Throws<ArgumentException>(() => new Money(100, "   "));
    }

    /// <summary>
    /// Verifies add/subtract operations require matching currencies.
    /// </summary>
    [Fact]
    public void MoneyAddSubtract_WhenCurrencyMismatched_ShouldThrowInvalidOperationException()
    {
        var usd = new Money(100, "USD");
        var eur = new Money(100, "EUR");

        Assert.Throws<InvalidOperationException>(() => usd.Add(eur));
        Assert.Throws<InvalidOperationException>(() => usd.Subtract(eur));
    }

    /// <summary>
    /// Verifies multiply enforces non-negative quantities.
    /// </summary>
    [Fact]
    public void MoneyMultiply_WhenQuantityInvalid_ShouldThrowArgumentOutOfRangeException()
    {
        var value = new Money(100, "USD");
        Assert.Throws<ArgumentOutOfRangeException>(() => value.Multiply(-1));
    }

    /// <summary>
    /// Verifies major-to-minor conversion uses midpoint away-from-zero rounding.
    /// </summary>
    [Fact]
    public void MoneyFromMajor_WhenHalfCentsPresent_ShouldRoundAwayFromZero()
    {
        var positive = Money.FromMajor(10.005m, "USD");
        var negative = Money.FromMajor(-10.005m, "USD");

        Assert.Equal(1001, positive.MinorAmount);
        Assert.Equal(-1001, negative.MinorAmount);
    }

    /// <summary>
    /// Verifies major/minor conversions respect custom unit scale.
    /// </summary>
    [Fact]
    public void MoneyFromAndToMajor_WithCustomScale_ShouldConvertAccurately()
    {
        var amount = Money.FromMajor(12.345m, "USD", minorUnitsPerMajor: 1000);

        Assert.Equal(12345, amount.MinorAmount);
        Assert.Equal(12.345m, amount.ToMajor(minorUnitsPerMajor: 1000));
    }

    /// <summary>
    /// Verifies tax rule constructor validates inputs and trims tax code.
    /// </summary>
    [Fact]
    public void TaxRuleConstructor_WhenInputsInvalid_ShouldThrow()
    {
        var valid = new TaxRule(" vat ", 500, isInclusive: false);
        Assert.Equal("vat", valid.TaxCode);

        Assert.Throws<ArgumentException>(() => new TaxRule(" ", 500, isInclusive: false));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TaxRule("VAT", -1, isInclusive: false));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TaxRule("VAT", 100_001, isInclusive: false));
    }

    /// <summary>
    /// Verifies exclusive tax calculation and gross calculation.
    /// </summary>
    [Fact]
    public void TaxRuleExclusive_WhenApplied_ShouldComputeExpectedTaxAndGross()
    {
        var rule = new TaxRule("VAT", 500, isInclusive: false);
        var net = new Money(1000, "USD");

        Money tax = rule.CalculateTax(net);
        Money gross = rule.CalculateGross(net);

        Assert.Equal(50, tax.MinorAmount);
        Assert.Equal(1050, gross.MinorAmount);
    }

    /// <summary>
    /// Verifies inclusive tax extracts tax portion from gross amount.
    /// </summary>
    [Fact]
    public void TaxRuleInclusive_WhenApplied_ShouldBackCalculateTax()
    {
        var rule = new TaxRule("VAT", 700, isInclusive: true);
        var gross = new Money(1070, "USD");

        Money tax = rule.CalculateTax(gross);
        Money unchangedGross = rule.CalculateGross(gross);

        Assert.Equal(70, tax.MinorAmount);
        Assert.Equal(1070, unchangedGross.MinorAmount);
    }

    /// <summary>
    /// Verifies zero rate or zero taxable amounts produce zero tax.
    /// </summary>
    [Fact]
    public void TaxRuleCalculateTax_WhenRateOrAmountZero_ShouldReturnZero()
    {
        var zeroRateRule = new TaxRule("VAT", 0, isInclusive: false);
        var standardRule = new TaxRule("VAT", 500, isInclusive: false);
        var amount = new Money(1000, "USD");

        Money taxAtZeroRate = zeroRateRule.CalculateTax(amount);
        Money taxAtZeroAmount = standardRule.CalculateTax(new Money(0, "USD"));

        Assert.Equal(0, taxAtZeroRate.MinorAmount);
        Assert.Equal(0, taxAtZeroAmount.MinorAmount);
    }
}
