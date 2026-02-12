// -----------------------------------------------------------------------------
// File: Application/ValidateRefundPolicyUseCaseTests.cs
// Purpose: Verifies refund policy validation outcomes for sale statuses and timing.
// Scope: Step 29 application use-case test coverage for refund policy.
// -----------------------------------------------------------------------------

using POS.Application.UseCases;
using POS.Domain.Entities;
using POS.Domain.Enums;
using POS.Domain.ValueObjects;
using Xunit;

namespace POS.Tests.Application;

/// <summary>
/// Tests for <see cref="ValidateRefundPolicyUseCase"/>.
/// </summary>
public sealed class ValidateRefundPolicyUseCaseTests
{
    /// <summary>
    /// Verifies manager approval is required for refunds.
    /// </summary>
    [Fact]
    public void Evaluate_WhenManagerApprovalMissing_ShouldDeny()
    {
        var useCase = new ValidateRefundPolicyUseCase();
        DateTime completedAtUtc = new DateTime(2026, 2, 10, 9, 30, 0, DateTimeKind.Utc);
        Sale sale = BuildCompletedSale(completedAtUtc);

        RefundPolicyEvaluation result = useCase.Evaluate(
            sale,
            requestUtc: completedAtUtc.AddDays(1),
            isManagerApproved: false);

        Assert.False(result.IsAllowed);
        Assert.Equal("Manager approval is required.", result.Reason);
    }

    /// <summary>
    /// Verifies voided sales cannot be refunded.
    /// </summary>
    [Fact]
    public void Evaluate_WhenSaleIsVoided_ShouldDeny()
    {
        var useCase = new ValidateRefundPolicyUseCase();
        DateTime completedAtUtc = new DateTime(2026, 2, 10, 9, 30, 0, DateTimeKind.Utc);
        Sale sale = BuildCompletedSale(completedAtUtc);
        sale.Void(completedAtUtc.AddHours(1));

        RefundPolicyEvaluation result = useCase.Evaluate(
            sale,
            requestUtc: completedAtUtc.AddDays(1),
            isManagerApproved: true);

        Assert.False(result.IsAllowed);
        Assert.Equal("Voided sales cannot be refunded.", result.Reason);
    }

    /// <summary>
    /// Verifies fully refunded sales are not eligible for additional refunds.
    /// </summary>
    [Fact]
    public void Evaluate_WhenSaleIsFullyRefunded_ShouldDeny()
    {
        var useCase = new ValidateRefundPolicyUseCase();
        DateTime completedAtUtc = new DateTime(2026, 2, 10, 9, 30, 0, DateTimeKind.Utc);
        Sale sale = BuildCompletedSale(completedAtUtc);
        sale.MarkRefunded(isFullyRefunded: true);

        RefundPolicyEvaluation result = useCase.Evaluate(
            sale,
            requestUtc: completedAtUtc.AddDays(1),
            isManagerApproved: true);

        Assert.False(result.IsAllowed);
        Assert.Equal("Sale is already fully refunded.", result.Reason);
    }

    /// <summary>
    /// Verifies refunds are denied for non-completed sales.
    /// </summary>
    [Fact]
    public void Evaluate_WhenSaleIsNotCompleted_ShouldDeny()
    {
        var useCase = new ValidateRefundPolicyUseCase();
        Sale sale = new(
            id: "sale-draft",
            branchId: "branch-1",
            registerId: "register-1",
            cashierUserId: "cashier-1",
            currencyCode: "USD",
            createdAtUtc: new DateTime(2026, 2, 10, 8, 0, 0, DateTimeKind.Utc));

        RefundPolicyEvaluation result = useCase.Evaluate(
            sale,
            requestUtc: new DateTime(2026, 2, 11, 8, 0, 0, DateTimeKind.Utc),
            isManagerApproved: true);

        Assert.False(result.IsAllowed);
        Assert.Equal("Only completed sales are eligible for refund.", result.Reason);
    }

    /// <summary>
    /// Verifies request timestamps earlier than sale completion are rejected.
    /// </summary>
    [Fact]
    public void Evaluate_WhenRequestIsBeforeCompletion_ShouldDeny()
    {
        var useCase = new ValidateRefundPolicyUseCase();
        DateTime completedAtUtc = new DateTime(2026, 2, 10, 9, 30, 0, DateTimeKind.Utc);
        Sale sale = BuildCompletedSale(completedAtUtc);

        RefundPolicyEvaluation result = useCase.Evaluate(
            sale,
            requestUtc: completedAtUtc.AddMinutes(-1),
            isManagerApproved: true);

        Assert.False(result.IsAllowed);
        Assert.Equal("Refund request time cannot be earlier than sale completion time.", result.Reason);
    }

    /// <summary>
    /// Verifies requests beyond the policy window are denied with elapsed metadata.
    /// </summary>
    [Fact]
    public void Evaluate_WhenRefundWindowExceeded_ShouldDenyWithWindowDetails()
    {
        var useCase = new ValidateRefundPolicyUseCase();
        DateTime completedAtUtc = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        Sale sale = BuildCompletedSale(completedAtUtc);

        RefundPolicyEvaluation result = useCase.Evaluate(
            sale,
            requestUtc: completedAtUtc.AddDays(31).AddMinutes(1),
            isManagerApproved: true,
            refundWindowDays: 30);

        Assert.False(result.IsAllowed);
        Assert.Equal("Refund window exceeded (30 days).", result.Reason);
        Assert.Equal(30, result.WindowDays);
        Assert.NotNull(result.ElapsedDays);
        Assert.True(result.ElapsedDays > 30d);
    }

    /// <summary>
    /// Verifies valid requests inside policy window are allowed.
    /// </summary>
    [Fact]
    public void Evaluate_WhenWithinWindowAndApproved_ShouldAllow()
    {
        var useCase = new ValidateRefundPolicyUseCase();
        DateTime completedAtUtc = new DateTime(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc);
        Sale sale = BuildCompletedSale(completedAtUtc);

        RefundPolicyEvaluation result = useCase.Evaluate(
            sale,
            requestUtc: completedAtUtc.AddDays(10),
            isManagerApproved: true,
            refundWindowDays: 30);

        Assert.True(result.IsAllowed);
        Assert.Null(result.Reason);
        Assert.Equal(30, result.WindowDays);
        Assert.NotNull(result.ElapsedDays);
        Assert.Equal(10d, result.ElapsedDays!.Value, precision: 6);
    }

    /// <summary>
    /// Verifies non-positive refund window values are rejected.
    /// </summary>
    [Fact]
    public void Evaluate_WhenRefundWindowIsInvalid_ShouldThrowArgumentOutOfRangeException()
    {
        var useCase = new ValidateRefundPolicyUseCase();
        Sale sale = BuildCompletedSale(new DateTime(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc));

        Assert.Throws<ArgumentOutOfRangeException>(() => useCase.Evaluate(
            sale,
            requestUtc: new DateTime(2026, 2, 2, 12, 0, 0, DateTimeKind.Utc),
            isManagerApproved: true,
            refundWindowDays: 0));
    }

    /// <summary>
    /// Verifies unspecified request timestamps are rejected.
    /// </summary>
    [Fact]
    public void Evaluate_WhenRequestTimestampKindIsUnspecified_ShouldThrowArgumentOutOfRangeException()
    {
        var useCase = new ValidateRefundPolicyUseCase();
        Sale sale = BuildCompletedSale(new DateTime(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc));

        Assert.Throws<ArgumentOutOfRangeException>(() => useCase.Evaluate(
            sale,
            requestUtc: new DateTime(2026, 2, 2, 12, 0, 0, DateTimeKind.Unspecified),
            isManagerApproved: true));
    }

    private static Sale BuildCompletedSale(DateTime completedAtUtc)
    {
        var sale = new Sale(
            id: "sale-1",
            branchId: "branch-1",
            registerId: "register-1",
            cashierUserId: "cashier-1",
            currencyCode: "USD",
            createdAtUtc: completedAtUtc.AddMinutes(-5));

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
