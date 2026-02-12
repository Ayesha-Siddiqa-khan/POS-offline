// -----------------------------------------------------------------------------
// File: Application/CheckoutResultDtoTests.cs
// Purpose: Verifies checkout-result DTO validation and normalization behavior.
// Scope: Step 32 application DTO test coverage for checkout result contracts.
// -----------------------------------------------------------------------------

using POS.Application.DTOs;
using POS.Domain.Enums;
using Xunit;

namespace POS.Tests.Application;

/// <summary>
/// Tests for <see cref="CheckoutResult"/> constructor rules.
/// </summary>
public sealed class CheckoutResultDtoTests
{
    /// <summary>
    /// Verifies constructor normalizes IDs/currency and converts local timestamps to UTC.
    /// </summary>
    [Fact]
    public void Constructor_WhenValid_ShouldNormalizeFields()
    {
        DateTime completedAtLocal = new DateTime(2026, 2, 12, 17, 45, 0, DateTimeKind.Local);
        IReadOnlyCollection<string> paymentIds = ["pay-1", "pay-2"];

        var result = new CheckoutResult(
            saleId: " sale-1001 ",
            status: SaleStatus.Completed,
            currencyCode: " usd ",
            subtotalMinor: 1000,
            taxMinor: 50,
            totalMinor: 1050,
            paidMinor: 1100,
            changeDueMinor: 50,
            completedAtUtc: completedAtLocal,
            paymentIds: paymentIds);

        Assert.Equal("sale-1001", result.SaleId);
        Assert.Equal(SaleStatus.Completed, result.Status);
        Assert.Equal("USD", result.CurrencyCode);
        Assert.Equal(1000, result.SubtotalMinor);
        Assert.Equal(50, result.TaxMinor);
        Assert.Equal(1050, result.TotalMinor);
        Assert.Equal(1100, result.PaidMinor);
        Assert.Equal(50, result.ChangeDueMinor);
        Assert.Equal(completedAtLocal.ToUniversalTime(), result.CompletedAtUtc);
        Assert.Equal(paymentIds, result.PaymentIds);
    }

    /// <summary>
    /// Verifies sale identifier is required.
    /// </summary>
    [Fact]
    public void Constructor_WhenSaleIdMissing_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new CheckoutResult(
            saleId: " ",
            status: SaleStatus.Completed,
            currencyCode: "USD",
            subtotalMinor: 1000,
            taxMinor: 50,
            totalMinor: 1050,
            paidMinor: 1050,
            changeDueMinor: 0,
            completedAtUtc: DateTime.UtcNow,
            paymentIds: ["pay-1"]));
    }

    /// <summary>
    /// Verifies currency code is required.
    /// </summary>
    [Fact]
    public void Constructor_WhenCurrencyMissing_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new CheckoutResult(
            saleId: "sale-1",
            status: SaleStatus.Completed,
            currencyCode: " ",
            subtotalMinor: 1000,
            taxMinor: 50,
            totalMinor: 1050,
            paidMinor: 1050,
            changeDueMinor: 0,
            completedAtUtc: DateTime.UtcNow,
            paymentIds: ["pay-1"]));
    }

    /// <summary>
    /// Verifies total cannot be negative.
    /// </summary>
    [Fact]
    public void Constructor_WhenTotalMinorNegative_ShouldThrowArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CheckoutResult(
            saleId: "sale-1",
            status: SaleStatus.Completed,
            currencyCode: "USD",
            subtotalMinor: 1000,
            taxMinor: 50,
            totalMinor: -1,
            paidMinor: 1050,
            changeDueMinor: 0,
            completedAtUtc: DateTime.UtcNow,
            paymentIds: ["pay-1"]));
    }

    /// <summary>
    /// Verifies paid amount cannot be negative.
    /// </summary>
    [Fact]
    public void Constructor_WhenPaidMinorNegative_ShouldThrowArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CheckoutResult(
            saleId: "sale-1",
            status: SaleStatus.Completed,
            currencyCode: "USD",
            subtotalMinor: 1000,
            taxMinor: 50,
            totalMinor: 1050,
            paidMinor: -1,
            changeDueMinor: 0,
            completedAtUtc: DateTime.UtcNow,
            paymentIds: ["pay-1"]));
    }

    /// <summary>
    /// Verifies timestamps with unspecified kind are rejected.
    /// </summary>
    [Fact]
    public void Constructor_WhenCompletedAtKindIsUnspecified_ShouldThrowArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CheckoutResult(
            saleId: "sale-1",
            status: SaleStatus.Completed,
            currencyCode: "USD",
            subtotalMinor: 1000,
            taxMinor: 50,
            totalMinor: 1050,
            paidMinor: 1050,
            changeDueMinor: 0,
            completedAtUtc: new DateTime(2026, 2, 12, 17, 45, 0, DateTimeKind.Unspecified),
            paymentIds: ["pay-1"]));
    }

    /// <summary>
    /// Verifies payment identifiers collection is required.
    /// </summary>
    [Fact]
    public void Constructor_WhenPaymentIdsNull_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new CheckoutResult(
            saleId: "sale-1",
            status: SaleStatus.Completed,
            currencyCode: "USD",
            subtotalMinor: 1000,
            taxMinor: 50,
            totalMinor: 1050,
            paidMinor: 1050,
            changeDueMinor: 0,
            completedAtUtc: DateTime.UtcNow,
            paymentIds: null!));
    }
}
