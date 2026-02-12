// -----------------------------------------------------------------------------
// File: Domain/SaleEntityTests.cs
// Purpose: Verifies Sale aggregate behavior for totals and state transitions.
// Scope: Step 33 domain test coverage for sale lifecycle rules.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Domain.ValueObjects;
using Xunit;

namespace POS.Tests.Domain;

/// <summary>
/// Tests for <see cref="Sale"/> domain behavior.
/// </summary>
public sealed class SaleEntityTests
{
    /// <summary>
    /// Verifies adding lines and payments recalculates totals in draft state.
    /// </summary>
    [Fact]
    public void AddLineAndPayment_WhenDraft_ShouldRecalculateTotals()
    {
        Sale sale = CreateDraftSale("sale-1");

        sale.AddLine(new SaleLine(
            id: "line-1",
            lineNumber: 1,
            productId: "product-1",
            productVariantId: null,
            quantity: 2,
            unitPrice: new Money(500, "USD"),
            taxRule: new TaxRule("VAT", 500, false)));

        sale.AddPayment(new Payment(
            id: "payment-1",
            saleId: sale.Id,
            method: PaymentMethod.Cash,
            amount: new Money(1050, "USD")));

        Assert.Equal(SaleStatus.Draft, sale.Status);
        Assert.Equal(1000, sale.Subtotal.MinorAmount);
        Assert.Equal(50, sale.TaxTotal.MinorAmount);
        Assert.Equal(1050, sale.Total.MinorAmount);
        Assert.Equal(1050, sale.PaidTotal.MinorAmount);
        Assert.Single(sale.Lines);
        Assert.Single(sale.Payments);
    }

    /// <summary>
    /// Verifies finalization fails when there are no line items.
    /// </summary>
    [Fact]
    public void FinalizeSale_WhenNoLines_ShouldThrowInvalidOperationException()
    {
        Sale sale = CreateDraftSale("sale-2");

        Assert.Throws<InvalidOperationException>(() => sale.FinalizeSale(DateTime.UtcNow));
    }

    /// <summary>
    /// Verifies finalization fails when payments do not cover the sale total.
    /// </summary>
    [Fact]
    public void FinalizeSale_WhenUnderpaid_ShouldThrowInvalidOperationException()
    {
        Sale sale = CreateDraftSale("sale-3");
        sale.AddLine(new SaleLine(
            id: "line-1",
            lineNumber: 1,
            productId: "product-1",
            productVariantId: null,
            quantity: 1,
            unitPrice: new Money(1000, "USD"),
            taxRule: new TaxRule("VAT", 500, false)));

        sale.AddPayment(new Payment(
            id: "payment-1",
            saleId: sale.Id,
            method: PaymentMethod.Cash,
            amount: new Money(900, "USD")));

        Assert.Throws<InvalidOperationException>(() => sale.FinalizeSale(DateTime.UtcNow));
    }

    /// <summary>
    /// Verifies completed sales can be voided only on the same UTC date.
    /// </summary>
    [Fact]
    public void CanBeVoided_WhenCompletedSameDay_ShouldReturnTrueOtherwiseFalse()
    {
        DateTime completedAtUtc = new DateTime(2026, 2, 12, 10, 0, 0, DateTimeKind.Utc);
        Sale sale = CreateCompletedSale("sale-4", completedAtUtc);

        bool canVoidSameDay = sale.CanBeVoided(new DateTime(2026, 2, 12, 23, 59, 0, DateTimeKind.Utc));
        bool canVoidNextDay = sale.CanBeVoided(new DateTime(2026, 2, 13, 0, 0, 0, DateTimeKind.Utc));

        Assert.True(canVoidSameDay);
        Assert.False(canVoidNextDay);
    }

    /// <summary>
    /// Verifies void operation throws when policy conditions are not met.
    /// </summary>
    [Fact]
    public void Void_WhenOutsideSameDayPolicy_ShouldThrowInvalidOperationException()
    {
        DateTime completedAtUtc = new DateTime(2026, 2, 12, 10, 0, 0, DateTimeKind.Utc);
        Sale sale = CreateCompletedSale("sale-5", completedAtUtc);

        Assert.Throws<InvalidOperationException>(() => sale.Void(
            currentUtc: new DateTime(2026, 2, 13, 8, 0, 0, DateTimeKind.Utc)));
    }

    /// <summary>
    /// Verifies refund state transitions are allowed from completed to partial/full.
    /// </summary>
    [Fact]
    public void MarkRefunded_WhenCompleted_ShouldTransitionToPartialThenFull()
    {
        Sale sale = CreateCompletedSale("sale-6", DateTime.UtcNow);

        sale.MarkRefunded(isFullyRefunded: false);
        Assert.Equal(SaleStatus.RefundedPartially, sale.Status);

        sale.MarkRefunded(isFullyRefunded: true);
        Assert.Equal(SaleStatus.RefundedFully, sale.Status);
    }

    /// <summary>
    /// Verifies voided sales cannot be marked as refunded.
    /// </summary>
    [Fact]
    public void MarkRefunded_WhenVoided_ShouldThrowInvalidOperationException()
    {
        DateTime completedAtUtc = new DateTime(2026, 2, 12, 10, 0, 0, DateTimeKind.Utc);
        Sale sale = CreateCompletedSale("sale-7", completedAtUtc);
        sale.Void(currentUtc: new DateTime(2026, 2, 12, 11, 0, 0, DateTimeKind.Utc));

        Assert.Throws<InvalidOperationException>(() => sale.MarkRefunded(isFullyRefunded: true));
    }

    /// <summary>
    /// Verifies draft-only edits are blocked once sale is completed.
    /// </summary>
    [Fact]
    public void SetCustomer_WhenSaleCompleted_ShouldThrowInvalidOperationException()
    {
        Sale sale = CreateCompletedSale("sale-8", DateTime.UtcNow);

        Assert.Throws<InvalidOperationException>(() => sale.SetCustomer("customer-1"));
    }

    private static Sale CreateDraftSale(string saleId)
    {
        return new Sale(
            id: saleId,
            branchId: "branch-1",
            registerId: "register-1",
            cashierUserId: "cashier-1",
            currencyCode: "USD",
            createdAtUtc: DateTime.UtcNow.AddMinutes(-5));
    }

    private static Sale CreateCompletedSale(string saleId, DateTime completedAtUtc)
    {
        Sale sale = CreateDraftSale(saleId);

        sale.AddLine(new SaleLine(
            id: "line-1",
            lineNumber: 1,
            productId: "product-1",
            productVariantId: null,
            quantity: 1,
            unitPrice: new Money(1000, "USD"),
            taxRule: new TaxRule("VAT", 500, false)));

        sale.AddPayment(new Payment(
            id: "payment-1",
            saleId: sale.Id,
            method: PaymentMethod.Cash,
            amount: new Money(1050, "USD")));

        sale.FinalizeSale(completedAtUtc);
        return sale;
    }
}
