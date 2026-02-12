// -----------------------------------------------------------------------------
// File: Services/BarcodeScannerService.cs
// Purpose: Generic scanner service for camera/wedge input normalization/events.
// Scope: Step 13 scanner infrastructure.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides scanner lifecycle state and normalized barcode notifications.
/// </summary>
public sealed class BarcodeScannerService : IBarcodeScannerService
{
    private const string CameraNotSupportedMessage = "Camera scanning is not configured in this build.";

    /// <inheritdoc />
    public event EventHandler<BarcodeScannedEventArgs>? BarcodeScanned;

    /// <inheritdoc />
    public bool IsRunning { get; private set; }

    /// <inheritdoc />
    public bool IsCameraScanSupported => false;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IsRunning = true;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IsRunning = false;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public string Normalize(string rawInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            throw new ArgumentException("Scanner input is required.", nameof(rawInput));
        }

        // Keyboard wedge scanners commonly include CR/LF/TAB suffixes; remove control chars.
        char[] cleanedChars = rawInput
            .Trim()
            .Where(static character => !char.IsControl(character))
            .ToArray();

        string normalized = new string(cleanedChars).Trim();
        if (normalized.Length == 0)
        {
            throw new ArgumentException("Scanner input did not contain a valid barcode value.", nameof(rawInput));
        }

        return normalized;
    }

    /// <summary>
    /// Accepts raw scanner input and raises <see cref="BarcodeScanned"/> when capture is running.
    /// </summary>
    /// <param name="rawInput">Raw scanner input.</param>
    public Task SubmitRawInputAsync(string rawInput, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsRunning)
        {
            return Task.CompletedTask;
        }

        string normalized = Normalize(rawInput);
        BarcodeScanned?.Invoke(this, new BarcodeScannedEventArgs(normalized));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<BarcodeCameraScanResult> ScanFromCameraAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(BarcodeCameraScanResult.NotSupported(CameraNotSupportedMessage));
    }
}
