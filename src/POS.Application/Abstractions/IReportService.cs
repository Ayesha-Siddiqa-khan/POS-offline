// -----------------------------------------------------------------------------
// File: Abstractions/IReportService.cs
// Purpose: Declares report-aggregation contracts for sales and inventory.
// Scope: Step 4 service contract skeletons.
// -----------------------------------------------------------------------------

using POS.Application.DTOs;
using POS.Domain.ValueObjects;

namespace POS.Application.Abstractions;

/// <summary>
/// Provides report summary calculations for on-device reporting.
/// </summary>
public interface IReportService
{
    /// <summary>
    /// Builds a sales summary report for the specified filter.
    /// </summary>
    /// <param name="filter">Report filter constraints.</param>
    /// <param name="currencyCode">Target report currency code.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Sales summary report snapshot.</returns>
    Task<SalesReportSnapshot> GetSalesSummaryAsync(ReportFilter filter, string currencyCode, CancellationToken cancellationToken = default);

    /// <summary>
    /// Builds an inventory summary report for the specified filter.
    /// </summary>
    /// <param name="filter">Report filter constraints.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Inventory summary report snapshot.</returns>
    Task<InventoryReportSnapshot> GetInventorySummaryAsync(ReportFilter filter, CancellationToken cancellationToken = default);
}

/// <summary>
/// Aggregated sales summary output.
/// </summary>
/// <param name="GrossSales">Gross sales amount.</param>
/// <param name="TaxTotal">Tax amount.</param>
/// <param name="NetSales">Net sales amount.</param>
/// <param name="CompletedSaleCount">Number of completed sales.</param>
/// <param name="VoidedSaleCount">Number of voided sales.</param>
/// <param name="RefundedSaleCount">Number of refunded sales.</param>
/// <param name="CashPaymentTotal">Total cash payment amount.</param>
/// <param name="ManualCardPaymentTotal">Total manual-card payment amount.</param>
/// <param name="CashPaymentCount">Number of cash payment records.</param>
/// <param name="ManualCardPaymentCount">Number of manual-card payment records.</param>
public sealed record SalesReportSnapshot(
    Money GrossSales,
    Money TaxTotal,
    Money NetSales,
    int CompletedSaleCount,
    int VoidedSaleCount,
    int RefundedSaleCount,
    Money CashPaymentTotal,
    Money ManualCardPaymentTotal,
    int CashPaymentCount,
    int ManualCardPaymentCount);

/// <summary>
/// Aggregated inventory summary output.
/// </summary>
/// <param name="DistinctProductCount">Distinct products included in the report window.</param>
/// <param name="TotalMovementCount">Total movement records included.</param>
/// <param name="NetQuantityDelta">Net quantity delta across included movements.</param>
public sealed record InventoryReportSnapshot(int DistinctProductCount, int TotalMovementCount, int NetQuantityDelta);
