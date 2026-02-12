// -----------------------------------------------------------------------------
// File: Infrastructure/ReceiptPrinterServiceTests.cs
// Purpose: Validates receipt artifact generation behavior.
// Scope: Step 13 printer infrastructure tests.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;
using POS.Infrastructure.Data;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="ReceiptPrinterService"/>.
/// </summary>
public sealed class ReceiptPrinterServiceTests
{
    /// <summary>
    /// Verifies availability and successful artifact generation.
    /// </summary>
    [Fact]
    public async Task PrintAsync_WithValidInput_ShouldCreateReceiptArtifact()
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), "pos-offline-tests", Guid.NewGuid().ToString("N"));
        string databasePath = Path.Combine(tempRoot, "data", "pos_test.db3");

        try
        {
            IReceiptPrinter service = new ReceiptPrinterService(new SqliteOptions { DatabasePath = databasePath });

            bool available = await service.IsAvailableAsync();
            ReceiptPrintResult result = await service.PrintAsync("sale-1", "Receipt content");

            Assert.True(available);
            Assert.True(result.IsSuccess);
            Assert.NotNull(result.JobId);
            Assert.True(File.Exists(result.JobId!));

            string persisted = await File.ReadAllTextAsync(result.JobId!);
            Assert.Contains("GeneratedUtc:", persisted);
            Assert.Contains("Receipt content", persisted);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    /// <summary>
    /// Verifies invalid document IDs return failed print results.
    /// </summary>
    [Fact]
    public async Task PrintAsync_WithoutDocumentId_ShouldFail()
    {
        IReceiptPrinter service = new ReceiptPrinterService();
        ReceiptPrintResult result = await service.PrintAsync(string.Empty, "Receipt content");

        Assert.False(result.IsSuccess);
        Assert.NotNull(result.FailureReason);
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
