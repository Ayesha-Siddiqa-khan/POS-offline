// -----------------------------------------------------------------------------
// File: DTOs/DailyReportExportRequest.cs
// Purpose: Defines report-export request and result payloads.
// Scope: Step 16 reporting CSV export DTOs.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;

namespace POS.Application.DTOs;

/// <summary>
/// Request payload for exporting daily report summaries.
/// </summary>
public sealed class DailyReportExportRequest
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DailyReportExportRequest"/> class.
    /// </summary>
    /// <param name="reportDateLocal">Report date in local device time.</param>
    /// <param name="filter">Applied report filter.</param>
    /// <param name="currencyCode">Currency code used for sales values.</param>
    /// <param name="salesSummary">Sales summary snapshot.</param>
    /// <param name="inventorySummary">Inventory summary snapshot.</param>
    /// <param name="lowStockItems">Low-stock rows included in the report snapshot.</param>
    public DailyReportExportRequest(
        DateTime reportDateLocal,
        ReportFilter filter,
        string currencyCode,
        SalesReportSnapshot salesSummary,
        InventoryReportSnapshot inventorySummary,
        IReadOnlyList<LowStockItemSnapshot>? lowStockItems = null)
    {
        if (string.IsNullOrWhiteSpace(currencyCode))
        {
            throw new ArgumentException("Currency code is required.", nameof(currencyCode));
        }

        string normalizedCurrencyCode = currencyCode.Trim().ToUpperInvariant();
        if (normalizedCurrencyCode.Length != 3 || !normalizedCurrencyCode.All(char.IsLetter))
        {
            throw new ArgumentException("Currency code must be a 3-letter value.", nameof(currencyCode));
        }

        // Export metadata should always be date-only in local time to match the page picker.
        ReportDateLocal = reportDateLocal.Date;
        Filter = filter ?? throw new ArgumentNullException(nameof(filter));
        CurrencyCode = normalizedCurrencyCode;
        SalesSummary = salesSummary ?? throw new ArgumentNullException(nameof(salesSummary));
        InventorySummary = inventorySummary ?? throw new ArgumentNullException(nameof(inventorySummary));
        LowStockItems = lowStockItems ?? Array.Empty<LowStockItemSnapshot>();
    }

    /// <summary>
    /// Gets report date in local device time.
    /// </summary>
    public DateTime ReportDateLocal { get; }

    /// <summary>
    /// Gets the applied report filter.
    /// </summary>
    public ReportFilter Filter { get; }

    /// <summary>
    /// Gets currency code used for sales values.
    /// </summary>
    public string CurrencyCode { get; }

    /// <summary>
    /// Gets sales summary snapshot.
    /// </summary>
    public SalesReportSnapshot SalesSummary { get; }

    /// <summary>
    /// Gets inventory summary snapshot.
    /// </summary>
    public InventoryReportSnapshot InventorySummary { get; }

    /// <summary>
    /// Gets low-stock rows included in export.
    /// </summary>
    public IReadOnlyList<LowStockItemSnapshot> LowStockItems { get; }
}

/// <summary>
/// Result payload describing the generated export file.
/// </summary>
public sealed record ReportExportResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReportExportResult"/> class.
    /// </summary>
    /// <param name="filePath">Absolute exported file path.</param>
    /// <param name="fileName">Generated file name.</param>
    /// <param name="sizeBytes">Export file size in bytes.</param>
    /// <param name="exportedAtUtc">UTC export timestamp.</param>
    public ReportExportResult(string filePath, string fileName, long sizeBytes, DateTime exportedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path is required.", nameof(filePath));
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File name is required.", nameof(fileName));
        }

        if (sizeBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeBytes), "Size must be zero or greater.");
        }

        if (exportedAtUtc.Kind == DateTimeKind.Unspecified)
        {
            throw new ArgumentOutOfRangeException(nameof(exportedAtUtc), "Timestamp kind must be UTC or Local.");
        }

        FilePath = filePath.Trim();
        FileName = fileName.Trim();
        SizeBytes = sizeBytes;
        ExportedAtUtc = exportedAtUtc.Kind == DateTimeKind.Utc ? exportedAtUtc : exportedAtUtc.ToUniversalTime();
    }

    /// <summary>
    /// Gets absolute exported file path.
    /// </summary>
    public string FilePath { get; }

    /// <summary>
    /// Gets generated file name.
    /// </summary>
    public string FileName { get; }

    /// <summary>
    /// Gets export file size in bytes.
    /// </summary>
    public long SizeBytes { get; }

    /// <summary>
    /// Gets export completion timestamp in UTC.
    /// </summary>
    public DateTime ExportedAtUtc { get; }
}
