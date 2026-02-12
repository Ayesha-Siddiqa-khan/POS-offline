// -----------------------------------------------------------------------------
// File: Application/CheckoutRequestDtoTests.cs
// Purpose: Verifies checkout request DTO validation and normalization behavior.
// Scope: Step 30 application DTO test coverage for checkout contracts.
// -----------------------------------------------------------------------------

using POS.Application.DTOs;
using POS.Domain.Enums;
using Xunit;

namespace POS.Tests.Application;

/// <summary>
/// Tests for <see cref="CheckoutRequest"/>, <see cref="CheckoutLineRequest"/>,
/// and <see cref="CheckoutPaymentRequest"/> constructor rules.
/// </summary>
public sealed class CheckoutRequestDtoTests
{
    /// <summary>
    /// Verifies checkout request trims text fields, normalizes currency, and normalizes request time to UTC.
    /// </summary>
    [Fact]
    public void Constructor_WhenValid_ShouldNormalizeFields()
    {
        DateTime localRequestedAt = new DateTime(2026, 2, 12, 16, 30, 0, DateTimeKind.Local);

        var request = new CheckoutRequest(
            branchId: " branch-1 ",
            registerId: " register-1 ",
            cashierUserId: " cashier-1 ",
            currencyCode: " usd ",
            lines:
            [
                new CheckoutLineRequest(
                    productId: " product-1 ",
                    productVariantId: " variant-1 ",
                    quantity: 2,
                    unitPriceMinor: 500,
                    taxCode: " VAT ",
                    taxRateBasisPoints: 500,
                    isTaxInclusive: false)
            ],
            payments:
            [
                new CheckoutPaymentRequest(
                    method: PaymentMethod.ManualCard,
                    amountMinor: 1100,
                    reference: " card-ref-1 ")
            ],
            customerId: " customer-1 ",
            customerDisplayName: " Alice ",
            requestedAtUtc: localRequestedAt);

        Assert.Equal("branch-1", request.BranchId);
        Assert.Equal("register-1", request.RegisterId);
        Assert.Equal("cashier-1", request.CashierUserId);
        Assert.Equal("USD", request.CurrencyCode);
        Assert.Equal("customer-1", request.CustomerId);
        Assert.Equal("Alice", request.CustomerDisplayName);
        Assert.Equal(localRequestedAt.ToUniversalTime(), request.RequestedAtUtc);

        CheckoutLineRequest line = Assert.Single(request.Lines);
        Assert.Equal("product-1", line.ProductId);
        Assert.Equal("variant-1", line.ProductVariantId);
        Assert.Equal("VAT", line.TaxCode);

        CheckoutPaymentRequest payment = Assert.Single(request.Payments);
        Assert.Equal(PaymentMethod.ManualCard, payment.Method);
        Assert.Equal("card-ref-1", payment.Reference);
    }

    /// <summary>
    /// Verifies checkout request rejects empty line collections.
    /// </summary>
    [Fact]
    public void Constructor_WhenLinesAreEmpty_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new CheckoutRequest(
            branchId: "branch-1",
            registerId: "register-1",
            cashierUserId: "cashier-1",
            currencyCode: "USD",
            lines: Array.Empty<CheckoutLineRequest>(),
            payments:
            [
                new CheckoutPaymentRequest(PaymentMethod.Cash, 100)
            ]));
    }

    /// <summary>
    /// Verifies checkout request rejects empty payment collections.
    /// </summary>
    [Fact]
    public void Constructor_WhenPaymentsAreEmpty_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new CheckoutRequest(
            branchId: "branch-1",
            registerId: "register-1",
            cashierUserId: "cashier-1",
            currencyCode: "USD",
            lines:
            [
                new CheckoutLineRequest("product-1", null, 1, 100, "VAT", 500, false)
            ],
            payments: Array.Empty<CheckoutPaymentRequest>()));
    }

    /// <summary>
    /// Verifies checkout request rejects timestamps with unspecified kind.
    /// </summary>
    [Fact]
    public void Constructor_WhenRequestedTimestampIsUnspecified_ShouldThrowArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CheckoutRequest(
            branchId: "branch-1",
            registerId: "register-1",
            cashierUserId: "cashier-1",
            currencyCode: "USD",
            lines:
            [
                new CheckoutLineRequest("product-1", null, 1, 100, "VAT", 500, false)
            ],
            payments:
            [
                new CheckoutPaymentRequest(PaymentMethod.Cash, 100)
            ],
            requestedAtUtc: new DateTime(2026, 2, 12, 16, 30, 0, DateTimeKind.Unspecified)));
    }

    /// <summary>
    /// Verifies line payload enforces quantity and unit-price constraints.
    /// </summary>
    [Fact]
    public void CheckoutLineRequest_WhenQuantityOrPriceInvalid_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CheckoutLineRequest(
            productId: "product-1",
            productVariantId: null,
            quantity: 0,
            unitPriceMinor: 100,
            taxCode: "VAT",
            taxRateBasisPoints: 500,
            isTaxInclusive: false));

        Assert.Throws<ArgumentOutOfRangeException>(() => new CheckoutLineRequest(
            productId: "product-1",
            productVariantId: null,
            quantity: 1,
            unitPriceMinor: -1,
            taxCode: "VAT",
            taxRateBasisPoints: 500,
            isTaxInclusive: false));
    }

    /// <summary>
    /// Verifies line payload enforces tax-code and tax-rate constraints.
    /// </summary>
    [Fact]
    public void CheckoutLineRequest_WhenTaxValuesInvalid_ShouldThrow()
    {
        Assert.Throws<ArgumentException>(() => new CheckoutLineRequest(
            productId: "product-1",
            productVariantId: null,
            quantity: 1,
            unitPriceMinor: 100,
            taxCode: " ",
            taxRateBasisPoints: 500,
            isTaxInclusive: false));

        Assert.Throws<ArgumentOutOfRangeException>(() => new CheckoutLineRequest(
            productId: "product-1",
            productVariantId: null,
            quantity: 1,
            unitPriceMinor: 100,
            taxCode: "VAT",
            taxRateBasisPoints: 100_001,
            isTaxInclusive: false));
    }

    /// <summary>
    /// Verifies payment payload enforces amount and manual-card reference requirements.
    /// </summary>
    [Fact]
    public void CheckoutPaymentRequest_WhenInvalid_ShouldThrow()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CheckoutPaymentRequest(
            method: PaymentMethod.Cash,
            amountMinor: 0));

        Assert.Throws<ArgumentException>(() => new CheckoutPaymentRequest(
            method: PaymentMethod.ManualCard,
            amountMinor: 100,
            reference: " "));
    }
}
