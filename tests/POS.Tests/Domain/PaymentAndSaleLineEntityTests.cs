// -----------------------------------------------------------------------------
// File: Domain/PaymentAndSaleLineEntityTests.cs
// Purpose: Verifies Payment and SaleLine domain behavior and guard clauses.
// Scope: Step 39 domain test coverage for payment/sale-line entities.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Domain.ValueObjects;
using Xunit;

namespace POS.Tests.Domain;

/// <summary>
/// Tests for <see cref="Payment"/> and <see cref="SaleLine"/>.
/// </summary>
public sealed class PaymentAndSaleLineEntityTests
{
    /// <summary>
    /// Verifies manual-card payment normalizes identifiers/reference and timestamps.
    /// </summary>
    [Fact]
    public void PaymentConstructor_WhenManualCardValid_ShouldNormalizeAndAssignValues()
    {
        DateTime paidAtLocal = new DateTime(2026, 2, 12, 15, 30, 0, DateTimeKind.Local);

        var payment = new Payment(
            id: " payment-1 ",
            saleId: " sale-1 ",
            method: PaymentMethod.ManualCard,
            amount: new Money(500, "USD"),
            reference: " card-ref-1 ",
            paidAtUtc: paidAtLocal);

        Assert.Equal("payment-1", payment.Id);
        Assert.Equal("sale-1", payment.SaleId);
        Assert.Equal(PaymentMethod.ManualCard, payment.Method);
        Assert.Equal(500, payment.Amount.MinorAmount);
        Assert.Equal("card-ref-1", payment.Reference);
        Assert.Equal(paidAtLocal.ToUniversalTime(), payment.PaidAtUtc);
    }

    /// <summary>
    /// Verifies manual-card payments require a reference value.
    /// </summary>
    [Fact]
    public void PaymentConstructor_WhenManualCardReferenceMissing_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Payment(
            id: "payment-1",
            saleId: "sale-1",
            method: PaymentMethod.ManualCard,
            amount: new Money(500, "USD"),
            reference: " "));
    }

    /// <summary>
    /// Verifies payment amount must be strictly greater than zero.
    /// </summary>
    [Fact]
    public void PaymentConstructor_WhenAmountNonPositive_ShouldThrowArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Payment(
            id: "payment-1",
            saleId: "sale-1",
            method: PaymentMethod.Cash,
            amount: new Money(0, "USD")));

        Assert.Throws<ArgumentOutOfRangeException>(() => new Payment(
            id: "payment-1",
            saleId: "sale-1",
            method: PaymentMethod.Cash,
            amount: new Money(-1, "USD")));
    }

    /// <summary>
    /// Verifies sale-line totals are computed correctly for tax-exclusive pricing.
    /// </summary>
    [Fact]
    public void SaleLineConstructor_WhenTaxExclusive_ShouldComputeSubtotalTaxAndTotal()
    {
        var line = new SaleLine(
            id: "line-1",
            lineNumber: 1,
            productId: "product-1",
            productVariantId: "variant-1",
            quantity: 2,
            unitPrice: new Money(500, "USD"),
            taxRule: new TaxRule("VAT", 500, isInclusive: false));

        Assert.Equal(1, line.LineNumber);
        Assert.Equal("product-1", line.ProductId);
        Assert.Equal("variant-1", line.ProductVariantId);
        Assert.Equal(2, line.Quantity);
        Assert.Equal("VAT", line.TaxCode);
        Assert.False(line.IsTaxInclusive);
        Assert.Equal(1000, line.LineSubtotal.MinorAmount);
        Assert.Equal(50, line.TaxAmount.MinorAmount);
        Assert.Equal(1050, line.LineTotal.MinorAmount);
    }

    /// <summary>
    /// Verifies sale-line totals are computed correctly for tax-inclusive pricing.
    /// </summary>
    [Fact]
    public void SaleLineConstructor_WhenTaxInclusive_ShouldBackCalculateTaxAndKeepTotal()
    {
        var line = new SaleLine(
            id: "line-1",
            lineNumber: 1,
            productId: "product-1",
            productVariantId: null,
            quantity: 1,
            unitPrice: new Money(1070, "USD"),
            taxRule: new TaxRule("VAT", 700, isInclusive: true));

        Assert.Null(line.ProductVariantId);
        Assert.True(line.IsTaxInclusive);
        Assert.Equal(1070, line.LineSubtotal.MinorAmount);
        Assert.Equal(70, line.TaxAmount.MinorAmount);
        Assert.Equal(1070, line.LineTotal.MinorAmount);
    }

    /// <summary>
    /// Verifies sale-line constructor enforces line number, quantity, and unit-price constraints.
    /// </summary>
    [Fact]
    public void SaleLineConstructor_WhenInputsInvalid_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SaleLine(
            id: "line-1",
            lineNumber: 0,
            productId: "product-1",
            productVariantId: null,
            quantity: 1,
            unitPrice: new Money(500, "USD"),
            taxRule: new TaxRule("VAT", 500, false)));

        Assert.Throws<ArgumentOutOfRangeException>(() => new SaleLine(
            id: "line-1",
            lineNumber: 1,
            productId: "product-1",
            productVariantId: null,
            quantity: 0,
            unitPrice: new Money(500, "USD"),
            taxRule: new TaxRule("VAT", 500, false)));

        Assert.Throws<ArgumentOutOfRangeException>(() => new SaleLine(
            id: "line-1",
            lineNumber: 1,
            productId: "product-1",
            productVariantId: null,
            quantity: 1,
            unitPrice: new Money(-1, "USD"),
            taxRule: new TaxRule("VAT", 500, false)));
    }
}
