// -----------------------------------------------------------------------------
// File: Services/ReportExportService.cs
// Purpose: Exports local report summaries into CSV files.
// Scope: Step 16 reporting CSV export infrastructure.
// -----------------------------------------------------------------------------

using System.Text;
using POS.Application.Abstractions;
using POS.Application.DTOs;
using POS.Domain.ValueObjects;
using POS.Infrastructure.Data;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides offline CSV export for report snapshots.
/// </summary>
public sealed class ReportExportService : IReportExportService
{
    private readonly string _exportsDirectoryPath;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportExportService"/> class.
    /// </summary>
    /// <param name="sqliteOptions">SQLite options used to derive local export directory.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="sqliteOptions"/> is <see langword="null"/>.</exception>
    public ReportExportService(SqliteOptions sqliteOptions)
    {
        ArgumentNullException.ThrowIfNull(sqliteOptions);
        sqliteOptions.Validate();

        string normalizedDatabasePath = Path.GetFullPath(sqliteOptions.DatabasePath);
        string? baseDirectory = Path.GetDirectoryName(normalizedDatabasePath);
        if (string.IsNullOrWhiteSpace(baseDirectory))
        {
            throw new InvalidOperationException("Unable to resolve export directory from configured database path.");
        }

        _exportsDirectoryPath = Path.Combine(baseDirectory, "exports");
    }

    /// <inheritdoc />
    public async Task<ReportExportResult> ExportDailySummaryCsvAsync(
        DailyReportExportRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        Directory.CreateDirectory(_exportsDirectoryPath);

        DateTime nowUtc = DateTime.UtcNow;
        string fileName = $"daily_report_{request.ReportDateLocal:yyyyMMdd}_{nowUtc:yyyyMMddHHmmss}.csv";
        string filePath = Path.Combine(_exportsDirectoryPath, fileName);

        string csv = BuildCsv(request);
        await File.WriteAllTextAsync(filePath, csv, Encoding.UTF8, cancellationToken).ConfigureAwait(false);

        FileInfo fileInfo = new(filePath);
        return new ReportExportResult(filePath, fileName, fileInfo.Length, nowUtc);
    }

    private static string BuildCsv(DailyReportExportRequest request)
    {
        StringBuilder builder = new();
        builder.AppendLine("Section,Metric,Value");

        AppendRow(builder, "Metadata", "Report Date (Local)", request.ReportDateLocal.ToString("yyyy-MM-dd"));
        AppendRow(builder, "Metadata", "From (UTC)", request.Filter.FromUtc.ToString("O"));
        AppendRow(builder, "Metadata", "To (UTC)", request.Filter.ToUtc.ToString("O"));
        AppendRow(builder, "Metadata", "Include Voided Sales", request.Filter.IncludeVoidedSales ? "Yes" : "No");
        AppendRow(builder, "Metadata", "Include Refunded Sales", request.Filter.IncludeRefundedSales ? "Yes" : "No");
        AppendRow(builder, "Metadata", "Currency", request.CurrencyCode);

        if (!string.IsNullOrWhiteSpace(request.Filter.SearchText))
        {
            AppendRow(builder, "Metadata", "Search Text", request.Filter.SearchText!);
        }

        AppendRow(builder, "Sales", "Gross Sales", FormatMoney(request.SalesSummary.GrossSales));
        AppendRow(builder, "Sales", "Tax Total", FormatMoney(request.SalesSummary.TaxTotal));
        AppendRow(builder, "Sales", "Net Sales", FormatMoney(request.SalesSummary.NetSales));
        AppendRow(builder, "Sales", "Completed Sales Count", request.SalesSummary.CompletedSaleCount.ToString());
        AppendRow(builder, "Sales", "Voided Sales Count", request.SalesSummary.VoidedSaleCount.ToString());
        AppendRow(builder, "Sales", "Refunded Sales Count", request.SalesSummary.RefundedSaleCount.ToString());
        AppendRow(builder, "Sales", "Cash Payment Total", FormatMoney(request.SalesSummary.CashPaymentTotal));
        AppendRow(builder, "Sales", "Manual Card Payment Total", FormatMoney(request.SalesSummary.ManualCardPaymentTotal));
        AppendRow(builder, "Sales", "Cash Payment Count", request.SalesSummary.CashPaymentCount.ToString());
        AppendRow(builder, "Sales", "Manual Card Payment Count", request.SalesSummary.ManualCardPaymentCount.ToString());

        AppendRow(builder, "Inventory", "Distinct Product Count", request.InventorySummary.DistinctProductCount.ToString());
        AppendRow(builder, "Inventory", "Movement Record Count", request.InventorySummary.TotalMovementCount.ToString());
        AppendRow(builder, "Inventory", "Net Quantity Delta", request.InventorySummary.NetQuantityDelta.ToString());
        AppendRow(builder, "Inventory", "Low Stock Item Count", request.LowStockItems.Count.ToString());

        foreach (LowStockItemSnapshot item in request.LowStockItems)
        {
            string metric = $"{item.Sku} ({item.ProductId})";
            string value = $"Name={item.Name};OnHand={item.OnHand};Threshold={item.Threshold}";
            AppendRow(builder, "LowStock", metric, value);
        }

        return builder.ToString();
    }

    private static string FormatMoney(Money money)
    {
        return $"{money.CurrencyCode} {money.ToMajor():0.00}";
    }

    private static void AppendRow(StringBuilder builder, string section, string metric, string value)
    {
        builder.Append(EscapeCsv(section));
        builder.Append(',');
        builder.Append(EscapeCsv(metric));
        builder.Append(',');
        builder.Append(EscapeCsv(value));
        builder.AppendLine();
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        bool requiresQuotes = value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
        if (!requiresQuotes)
        {
            return value;
        }

        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
