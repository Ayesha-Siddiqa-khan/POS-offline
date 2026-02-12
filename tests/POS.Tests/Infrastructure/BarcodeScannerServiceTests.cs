// -----------------------------------------------------------------------------
// File: Infrastructure/BarcodeScannerServiceTests.cs
// Purpose: Validates scanner normalization and event behavior.
// Scope: Step 13 scanner infrastructure tests.
// -----------------------------------------------------------------------------

using POS.Infrastructure.Services;
using POS.Application.Abstractions;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="BarcodeScannerService"/>.
/// </summary>
public sealed class BarcodeScannerServiceTests
{
    /// <summary>
    /// Verifies scanner start/stop state and normalized event payload.
    /// </summary>
    [Fact]
    public async Task SubmitRawInput_WhenRunning_ShouldRaiseNormalizedBarcode()
    {
        var service = new BarcodeScannerService();
        string? captured = null;
        service.BarcodeScanned += (_, args) => captured = args.Barcode;

        await service.StartAsync();
        await service.SubmitRawInputAsync(" 12345\r\n");

        Assert.True(service.IsRunning);
        Assert.Equal("12345", captured);

        await service.StopAsync();
        Assert.False(service.IsRunning);
    }

    /// <summary>
    /// Verifies input is ignored while service is not running.
    /// </summary>
    [Fact]
    public async Task SubmitRawInput_WhenStopped_ShouldNotRaiseEvent()
    {
        var service = new BarcodeScannerService();
        int raised = 0;
        service.BarcodeScanned += (_, _) => raised++;

        await service.SubmitRawInputAsync("ABC123");
        Assert.Equal(0, raised);
    }

    /// <summary>
    /// Verifies camera scan path reports explicit not-supported state in current baseline build.
    /// </summary>
    [Fact]
    public async Task ScanFromCameraAsync_DefaultImplementation_ShouldReturnNotSupported()
    {
        var service = new BarcodeScannerService();

        Assert.False(service.IsCameraScanSupported);

        BarcodeCameraScanResult result = await service.ScanFromCameraAsync();
        Assert.Equal(BarcodeCameraScanStatus.NotSupported, result.Status);
        Assert.Null(result.Barcode);
        Assert.False(string.IsNullOrWhiteSpace(result.Message));
    }
}
