// -----------------------------------------------------------------------------
// File: Abstractions/IBarcodeScannerService.cs
// Purpose: Declares scanner lifecycle and barcode event contracts.
// Scope: Step 4 service contract skeletons.
// -----------------------------------------------------------------------------

namespace POS.Application.Abstractions;

/// <summary>
/// Provides barcode scanning events for camera and wedge-scanner adapters.
/// </summary>
public interface IBarcodeScannerService
{
    /// <summary>
    /// Raised when a normalized barcode value is captured.
    /// </summary>
    event EventHandler<BarcodeScannedEventArgs>? BarcodeScanned;

    /// <summary>
    /// Gets a value indicating whether scanner capture is active.
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// Gets a value indicating whether camera-based scan is supported on the current build/device.
    /// </summary>
    bool IsCameraScanSupported { get; }

    /// <summary>
    /// Starts scanner capture.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A task that completes when capture starts.</returns>
    Task StartAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Stops scanner capture.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A task that completes when capture stops.</returns>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Normalizes raw scanner input into comparable barcode text.
    /// </summary>
    /// <param name="rawInput">Raw input stream value.</param>
    /// <returns>Normalized barcode value.</returns>
    string Normalize(string rawInput);

    /// <summary>
    /// Submits raw scanner input and raises <see cref="BarcodeScanned"/> when running.
    /// </summary>
    /// <param name="rawInput">Raw scanner input payload.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A task that completes after input is processed.</returns>
    Task SubmitRawInputAsync(string rawInput, CancellationToken cancellationToken = default);

    /// <summary>
    /// Attempts to scan a barcode through camera workflow.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Camera scan result payload.</returns>
    Task<BarcodeCameraScanResult> ScanFromCameraAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Event payload for barcode scan notifications.
/// </summary>
public sealed class BarcodeScannedEventArgs : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BarcodeScannedEventArgs"/> class.
    /// </summary>
    /// <param name="barcode">Normalized barcode value.</param>
    /// <exception cref="ArgumentException">Thrown when barcode is empty.</exception>
    public BarcodeScannedEventArgs(string barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode))
        {
            throw new ArgumentException("Barcode value is required.", nameof(barcode));
        }

        Barcode = barcode.Trim();
    }

    /// <summary>
    /// Gets normalized barcode value.
    /// </summary>
    public string Barcode { get; }
}

/// <summary>
/// Outcome states for camera-based barcode scan attempts.
/// </summary>
public enum BarcodeCameraScanStatus
{
    /// <summary>
    /// Scan completed and produced a barcode.
    /// </summary>
    Success = 1,

    /// <summary>
    /// Scan flow was canceled by the user.
    /// </summary>
    Cancelled = 2,

    /// <summary>
    /// Camera scan is not supported in the current runtime configuration.
    /// </summary>
    NotSupported = 3,

    /// <summary>
    /// Scan flow failed due to runtime error.
    /// </summary>
    Failed = 4
}

/// <summary>
/// Represents the result of camera barcode scan execution.
/// </summary>
public sealed class BarcodeCameraScanResult
{
    private BarcodeCameraScanResult(BarcodeCameraScanStatus status, string? barcode, string? message)
    {
        if (status == BarcodeCameraScanStatus.Success && string.IsNullOrWhiteSpace(barcode))
        {
            throw new ArgumentException("Successful camera scan must include a barcode.", nameof(barcode));
        }

        Status = status;
        Barcode = string.IsNullOrWhiteSpace(barcode) ? null : barcode.Trim();
        Message = string.IsNullOrWhiteSpace(message) ? null : message.Trim();
    }

    /// <summary>
    /// Gets scan status.
    /// </summary>
    public BarcodeCameraScanStatus Status { get; }

    /// <summary>
    /// Gets scanned barcode when status is <see cref="BarcodeCameraScanStatus.Success"/>.
    /// </summary>
    public string? Barcode { get; }

    /// <summary>
    /// Gets optional status message.
    /// </summary>
    public string? Message { get; }

    /// <summary>
    /// Creates a successful camera scan result.
    /// </summary>
    /// <param name="barcode">Scanned barcode value.</param>
    /// <returns>Successful camera scan result.</returns>
    public static BarcodeCameraScanResult Success(string barcode)
    {
        return new BarcodeCameraScanResult(BarcodeCameraScanStatus.Success, barcode, null);
    }

    /// <summary>
    /// Creates a canceled camera scan result.
    /// </summary>
    /// <param name="message">Optional cancellation message.</param>
    /// <returns>Canceled camera scan result.</returns>
    public static BarcodeCameraScanResult Cancelled(string? message = null)
    {
        return new BarcodeCameraScanResult(BarcodeCameraScanStatus.Cancelled, null, message);
    }

    /// <summary>
    /// Creates a not-supported camera scan result.
    /// </summary>
    /// <param name="message">Optional not-supported message.</param>
    /// <returns>Not-supported camera scan result.</returns>
    public static BarcodeCameraScanResult NotSupported(string? message = null)
    {
        return new BarcodeCameraScanResult(BarcodeCameraScanStatus.NotSupported, null, message);
    }

    /// <summary>
    /// Creates a failed camera scan result.
    /// </summary>
    /// <param name="message">Failure message.</param>
    /// <returns>Failed camera scan result.</returns>
    public static BarcodeCameraScanResult Failed(string message)
    {
        return new BarcodeCameraScanResult(BarcodeCameraScanStatus.Failed, null, message);
    }
}
