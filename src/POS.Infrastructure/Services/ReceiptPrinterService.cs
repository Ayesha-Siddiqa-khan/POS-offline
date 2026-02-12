// -----------------------------------------------------------------------------
// File: Services/ReceiptPrinterService.cs
// Purpose: Generic offline receipt print service with file-spool fallback.
// Scope: Step 13 printer infrastructure.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;
using POS.Infrastructure.Data;
using System.Text;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides a generic print output service that writes printable receipt artifacts to local storage.
/// This baseline remains transport-agnostic and can be replaced later by ESC/POS platform adapters.
/// </summary>
public sealed class ReceiptPrinterService : IReceiptPrinter
{
    private readonly string _outputDirectory;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReceiptPrinterService"/> class.
    /// </summary>
    public ReceiptPrinterService()
    {
        _outputDirectory = BuildDefaultOutputDirectory();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ReceiptPrinterService"/> class.
    /// </summary>
    /// <param name="sqliteOptions">SQLite options used to resolve a deterministic local output path.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="sqliteOptions"/> is <see langword="null"/>.</exception>
    public ReceiptPrinterService(SqliteOptions sqliteOptions)
    {
        ArgumentNullException.ThrowIfNull(sqliteOptions);
        _outputDirectory = BuildOutputDirectoryFromDatabase(sqliteOptions.DatabasePath);
    }

    /// <inheritdoc />
    public async Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return await EnsureOutputDirectoryWritableAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<ReceiptPrintResult> PrintAsync(
        string documentId,
        string printableContent,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(documentId))
        {
            return ReceiptPrintResult.Failure("Document ID is required.");
        }

        if (string.IsNullOrWhiteSpace(printableContent))
        {
            return ReceiptPrintResult.Failure("Printable content is required.");
        }

        bool isAvailable = await EnsureOutputDirectoryWritableAsync(cancellationToken).ConfigureAwait(false);
        if (!isAvailable)
        {
            return ReceiptPrintResult.Failure("Receipt output directory is unavailable.");
        }

        string safeDocumentId = SanitizeFileName(documentId);
        string fileName = $"{DateTime.UtcNow:yyyyMMdd_HHmmssfff}_{safeDocumentId}.txt";
        string outputPath = Path.Combine(_outputDirectory, fileName);

        string content = BuildPersistedContent(printableContent);
        try
        {
            await File.WriteAllTextAsync(outputPath, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken)
                .ConfigureAwait(false);
            return ReceiptPrintResult.Success(outputPath);
        }
        catch (Exception ex)
        {
            return ReceiptPrintResult.Failure($"Failed to write receipt artifact: {ex.Message}");
        }
    }

    private static string BuildDefaultOutputDirectory()
    {
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string basePath = string.IsNullOrWhiteSpace(localAppData) ? AppContext.BaseDirectory : localAppData;
        return Path.Combine(basePath, "POSOffline", "receipts");
    }

    private static string BuildOutputDirectoryFromDatabase(string databasePath)
    {
        string fullPath = Path.GetFullPath(databasePath);
        string? directory = Path.GetDirectoryName(fullPath);
        string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string basePath = string.IsNullOrWhiteSpace(directory)
            ? (string.IsNullOrWhiteSpace(localAppData) ? AppContext.BaseDirectory : localAppData)
            : directory;
        return Path.Combine(basePath, "receipts");
    }

    private static string SanitizeFileName(string value)
    {
        string normalized = value.Trim();
        foreach (char invalidCharacter in Path.GetInvalidFileNameChars())
        {
            normalized = normalized.Replace(invalidCharacter, '_');
        }

        return normalized.Length == 0 ? "receipt" : normalized;
    }

    private async Task<bool> EnsureOutputDirectoryWritableAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            Directory.CreateDirectory(_outputDirectory);

            string probePath = Path.Combine(_outputDirectory, $".probe_{Guid.NewGuid():N}.tmp");
            await File.WriteAllTextAsync(probePath, "probe", cancellationToken).ConfigureAwait(false);
            File.Delete(probePath);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string BuildPersistedContent(string printableContent)
    {
        // Prefix payload with metadata that can later be consumed by a platform print transport.
        return $"GeneratedUtc: {DateTime.UtcNow:O}{Environment.NewLine}{printableContent}";
    }
}
