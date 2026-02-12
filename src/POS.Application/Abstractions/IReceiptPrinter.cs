// -----------------------------------------------------------------------------
// File: Abstractions/IReceiptPrinter.cs
// Purpose: Declares generic receipt output contracts.
// Scope: Step 4 service contract skeletons.
// -----------------------------------------------------------------------------

namespace POS.Application.Abstractions;

/// <summary>
/// Provides receipt print operations independent of transport implementation.
/// </summary>
public interface IReceiptPrinter
{
    /// <summary>
    /// Prints provided receipt content.
    /// </summary>
    /// <param name="documentId">Logical receipt/document ID.</param>
    /// <param name="printableContent">Printable content payload.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Print execution result.</returns>
    Task<ReceiptPrintResult> PrintAsync(string documentId, string printableContent, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether printer output is available on current device context.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns><see langword="true"/> when print output is available.</returns>
    Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Result payload for a print request.
/// </summary>
public sealed record ReceiptPrintResult
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ReceiptPrintResult"/> class.
    /// </summary>
    /// <param name="isSuccess">Indicates whether print operation succeeded.</param>
    /// <param name="failureReason">Optional failure reason when print fails.</param>
    /// <param name="jobId">Optional printer job identifier.</param>
    public ReceiptPrintResult(bool isSuccess, string? failureReason, string? jobId)
    {
        if (!isSuccess && string.IsNullOrWhiteSpace(failureReason))
        {
            throw new ArgumentException("Failed print results must include a reason.", nameof(failureReason));
        }

        IsSuccess = isSuccess;
        FailureReason = failureReason;
        JobId = string.IsNullOrWhiteSpace(jobId) ? null : jobId.Trim();
    }

    /// <summary>
    /// Gets a value indicating whether print succeeded.
    /// </summary>
    public bool IsSuccess { get; }

    /// <summary>
    /// Gets failure reason when print fails.
    /// </summary>
    public string? FailureReason { get; }

    /// <summary>
    /// Gets optional printer job identifier.
    /// </summary>
    public string? JobId { get; }

    /// <summary>
    /// Creates a successful print result.
    /// </summary>
    /// <param name="jobId">Optional job identifier.</param>
    /// <returns>Successful print result.</returns>
    public static ReceiptPrintResult Success(string? jobId = null) => new(true, null, jobId);

    /// <summary>
    /// Creates a failed print result.
    /// </summary>
    /// <param name="reason">Failure reason.</param>
    /// <returns>Failed print result.</returns>
    public static ReceiptPrintResult Failure(string reason) => new(false, reason, null);
}