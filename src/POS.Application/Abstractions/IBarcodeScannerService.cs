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