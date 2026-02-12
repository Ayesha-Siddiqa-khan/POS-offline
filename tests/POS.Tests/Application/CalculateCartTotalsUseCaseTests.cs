// -----------------------------------------------------------------------------
// File: Application/CalculateCartTotalsUseCaseTests.cs
// Purpose: Verifies cart totals calculations for inclusive/exclusive tax flows.
// Scope: Step 28 application use-case test coverage for checkout totals.
// -----------------------------------------------------------------------------

using POS.Application.DTOs;
using POS.Application.UseCases;
using Xunit;

namespace POS.Tests.Application;

/// <summary>
/// Tests for <see cref="CalculateCartTotalsUseCase"/>.
/// </summary>
public sealed class CalculateCartTotalsUseCaseTests
{
    /// <summary>
    /// Verifies exclusive-tax lines aggregate subtotal, tax, and grand total correctly.
    /// </summary>
    [Fact]
    public void Execute_WhenLinesAreTaxExclusive_ShouldReturnAggregatedTotals()
    {
        var useCase = new CalculateCartTotalsUseCase();
        CheckoutLineRequest[] lines =
        [
            new CheckoutLineRequest(
                productId: "product-1",
                productVariantId: null,
                quantity: 2,
                unitPriceMinor: 100,
                taxCode: "VAT",
                taxRateBasisPoints: 500,
                isTaxInclusive: false),
            new CheckoutLineRequest(
                productId: "product-2",
                productVariantId: "variant-1",
                quantity: 1,
                unitPriceMinor: 350,
                taxCode: "VAT",
                taxRateBasisPoints: 1000,
                isTaxInclusive: false)
        ];

        CartTotalsResult result = useCase.Execute(lines, "usd");

        Assert.Equal("USD", result.CurrencyCode);
        Assert.Equal(2, result.LineCount);
        Assert.Equal(3, result.ItemCount);
        Assert.Equal(550, result.SubtotalMinor);
        Assert.Equal(45, result.TaxMinor);
        Assert.Equal(595, result.GrandTotalMinor);
    }

    /// <summary>
    /// Verifies inclusive-tax lines keep subtotal as grand total while extracting tax portion.
    /// </summary>
    [Fact]
    public void Execute_WhenLineIsTaxInclusive_ShouldExtractTaxAndKeepGrandTotalEqualToSubtotal()
    {
        var useCase = new CalculateCartTotalsUseCase();
        CheckoutLineRequest[] lines =
        [
            new CheckoutLineRequest(
                productId: "product-1",
                productVariantId: null,
                quantity: 1,
                unitPriceMinor: 1070,
                taxCode: "VAT",
                taxRateBasisPoints: 700,
                isTaxInclusive: true)
        ];

        CartTotalsResult result = useCase.Execute(lines, "USD");

        Assert.Equal(1, result.LineCount);
        Assert.Equal(1, result.ItemCount);
        Assert.Equal(1070, result.SubtotalMinor);
        Assert.Equal(70, result.TaxMinor);
        Assert.Equal(1070, result.GrandTotalMinor);
    }

    /// <summary>
    /// Verifies empty line sets return zero-valued totals with normalized currency.
    /// </summary>
    [Fact]
    public void Execute_WhenLinesAreEmpty_ShouldReturnZeroTotals()
    {
        var useCase = new CalculateCartTotalsUseCase();

        CartTotalsResult result = useCase.Execute(Array.Empty<CheckoutLineRequest>(), "eur");

        Assert.Equal("EUR", result.CurrencyCode);
        Assert.Equal(0, result.LineCount);
        Assert.Equal(0, result.ItemCount);
        Assert.Equal(0, result.SubtotalMinor);
        Assert.Equal(0, result.TaxMinor);
        Assert.Equal(0, result.GrandTotalMinor);
    }

    /// <summary>
    /// Verifies invalid currency input is rejected.
    /// </summary>
    [Fact]
    public void Execute_WhenCurrencyCodeIsInvalid_ShouldThrowArgumentException()
    {
        var useCase = new CalculateCartTotalsUseCase();

        Assert.Throws<ArgumentException>(() => useCase.Execute(Array.Empty<CheckoutLineRequest>(), "US"));
    }

    /// <summary>
    /// Verifies null line enumerable is rejected.
    /// </summary>
    [Fact]
    public void Execute_WhenLinesAreNull_ShouldThrowArgumentNullException()
    {
        var useCase = new CalculateCartTotalsUseCase();

        Assert.Throws<ArgumentNullException>(() => useCase.Execute(null!, "USD"));
    }
}
