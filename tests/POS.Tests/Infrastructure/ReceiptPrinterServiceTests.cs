// -----------------------------------------------------------------------------
// File: Infrastructure/ReceiptPrinterServiceTests.cs
// Purpose: Validates generic receipt printer stub behavior.
// Scope: Step 13 printer infrastructure tests.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="ReceiptPrinterService"/>.
/// </summary>
public sealed class ReceiptPrinterServiceTests
{
    /// <summary>
    /// Verifies availability and successful stub print result generation.
    /// </summary>
    [Fact]
    public async Task PrintAsync_WithValidInput_ShouldReturnSuccess()
    {
        IReceiptPrinter service = new ReceiptPrinterService();

        bool available = await service.IsAvailableAsync();
        ReceiptPrintResult result = await service.PrintAsync("sale-1", "Receipt content");

        Assert.True(available);
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.JobId);
    }

    /// <summary>
    /// Verifies missing print content returns a failed result with reason.
    /// </summary>
    [Fact]
    public async Task PrintAsync_WithoutContent_ShouldFail()
    {
        IReceiptPrinter service = new ReceiptPrinterService();

        ReceiptPrintResult result = await service.PrintAsync("sale-1", string.Empty);

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.FailureReason);
    }
}
