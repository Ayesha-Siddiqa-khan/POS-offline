// -----------------------------------------------------------------------------
// File: DTOs/ReportFilter.cs
// Purpose: Defines report-query filtering payload.
// Scope: Step 4 DTO skeletons.
// -----------------------------------------------------------------------------

namespace POS.Application.DTOs;

/// <summary>
/// Filter criteria for local report queries.
/// </summary>
public sealed class ReportFilter
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReportFilter"/> class.
    /// </summary>
    /// <param name="fromUtc">Start timestamp for report range.</param>
    /// <param name="toUtc">End timestamp for report range.</param>
    /// <param name="branchId">Optional branch constraint.</param>
    /// <param name="registerId">Optional register constraint.</param>
    /// <param name="includeVoidedSales">Whether voided sales should be included.</param>
    /// <param name="includeRefundedSales">Whether refunded sales should be included.</param>
    /// <param name="searchText">Optional text search input.</param>
    public ReportFilter(
        DateTime fromUtc,
        DateTime toUtc,
        string? branchId = null,
        string? registerId = null,
        bool includeVoidedSales = true,
        bool includeRefundedSales = true,
        string? searchText = null)
    {
        FromUtc = EnsureUtc(fromUtc, nameof(fromUtc));
        ToUtc = EnsureUtc(toUtc, nameof(toUtc));

        if (ToUtc < FromUtc)
        {
            throw new ArgumentException("Report end timestamp must be on or after start timestamp.", nameof(toUtc));
        }

        BranchId = string.IsNullOrWhiteSpace(branchId) ? null : branchId.Trim();
        RegisterId = string.IsNullOrWhiteSpace(registerId) ? null : registerId.Trim();
        IncludeVoidedSales = includeVoidedSales;
        IncludeRefundedSales = includeRefundedSales;
        SearchText = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim();
    }

    /// <summary>
    /// Gets report range start in UTC.
    /// </summary>
    public DateTime FromUtc { get; }

    /// <summary>
    /// Gets report range end in UTC.
    /// </summary>
    public DateTime ToUtc { get; }

    /// <summary>
    /// Gets optional branch constraint.
    /// </summary>
    public string? BranchId { get; }

    /// <summary>
    /// Gets optional register constraint.
    /// </summary>
    public string? RegisterId { get; }

    /// <summary>
    /// Gets a value indicating whether voided sales are included.
    /// </summary>
    public bool IncludeVoidedSales { get; }

    /// <summary>
    /// Gets a value indicating whether refunded sales are included.
    /// </summary>
    public bool IncludeRefundedSales { get; }

    /// <summary>
    /// Gets optional free-text search value.
    /// </summary>
    public string? SearchText { get; }

    private static DateTime EnsureUtc(DateTime value, string parameterName)
    {
        if (value.Kind == DateTimeKind.Unspecified)
        {
            throw new ArgumentOutOfRangeException(parameterName, "Timestamp kind must be UTC or Local.");
        }

        return value.Kind == DateTimeKind.Utc ? value : value.ToUniversalTime();
    }
}