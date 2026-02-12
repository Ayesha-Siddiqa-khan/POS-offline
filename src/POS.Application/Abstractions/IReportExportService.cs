// -----------------------------------------------------------------------------
// File: Abstractions/IReportExportService.cs
// Purpose: Declares local report export contracts.
// Scope: Step 16 reporting CSV export service abstraction.
// -----------------------------------------------------------------------------

using POS.Application.DTOs;

namespace POS.Application.Abstractions;

/// <summary>
/// Provides local report export operations.
/// </summary>
public interface IReportExportService
{
    /// <summary>
    /// Exports the provided daily report summary into a CSV file.
    /// </summary>
    /// <param name="request">Export request payload.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Export result metadata including saved file path.</returns>
    Task<ReportExportResult> ExportDailySummaryCsvAsync(
        DailyReportExportRequest request,
        CancellationToken cancellationToken = default);
}

