// -----------------------------------------------------------------------------
// File: Services/ReceiptPrinterService.cs
// Purpose: Generic offline receipt print stub service.
// Scope: Step 13 printer infrastructure.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides a generic print stub that can be replaced by platform-specific printers.
/// </summary>
public sealed class ReceiptPrinterService : IReceiptPrinter
{
    /// <inheritdoc />
    public Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(true);
    }

    /// <inheritdoc />
    public Task<ReceiptPrintResult> PrintAsync(
        string documentId,
        string printableContent,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(documentId))
        {
            return Task.FromResult(ReceiptPrintResult.Failure("Document ID is required."));
        }

        if (string.IsNullOrWhiteSpace(printableContent))
        {
            return Task.FromResult(ReceiptPrintResult.Failure("Printable content is required."));
        }

        // Stub behavior: produce a deterministic success payload so UI flow can proceed offline.
        string jobId = $"stub-{Guid.NewGuid():N}";
        return Task.FromResult(ReceiptPrintResult.Success(jobId));
    }
}
