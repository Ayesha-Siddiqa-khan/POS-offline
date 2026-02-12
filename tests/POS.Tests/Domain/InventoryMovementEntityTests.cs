// -----------------------------------------------------------------------------
// File: Domain/InventoryMovementEntityTests.cs
// Purpose: Verifies InventoryMovement domain guard clauses and normalization.
// Scope: Step 36 domain test coverage for inventory movement rules.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;
using POS.Domain.Enums;
using Xunit;

namespace POS.Tests.Domain;

/// <summary>
/// Tests for <see cref="InventoryMovement"/>.
/// </summary>
public sealed class InventoryMovementEntityTests
{
    /// <summary>
    /// Verifies positive-direction movement types accept positive deltas.
    /// </summary>
    [Fact]
    public void Constructor_ForPositiveDirectionTypes_WithPositiveDelta_ShouldSucceed()
    {
        InventoryMovement stockIn = CreateMovement(InventoryMovementType.StockIn, +5);
        InventoryMovement refundIn = CreateMovement(InventoryMovementType.RefundIn, +2);
        InventoryMovement voidReversal = CreateMovement(InventoryMovementType.VoidReversal, +1);

        Assert.Equal(+5, stockIn.QuantityDelta);
        Assert.Equal(+2, refundIn.QuantityDelta);
        Assert.Equal(+1, voidReversal.QuantityDelta);
    }

    /// <summary>
    /// Verifies negative-direction movement types accept negative deltas.
    /// </summary>
    [Fact]
    public void Constructor_ForNegativeDirectionTypes_WithNegativeDelta_ShouldSucceed()
    {
        InventoryMovement stockOut = CreateMovement(InventoryMovementType.StockOut, -3);
        InventoryMovement saleOut = CreateMovement(InventoryMovementType.SaleOut, -7);

        Assert.Equal(-3, stockOut.QuantityDelta);
        Assert.Equal(-7, saleOut.QuantityDelta);
    }

    /// <summary>
    /// Verifies non-adjustment movements reject zero deltas.
    /// </summary>
    [Fact]
    public void Constructor_WhenDeltaIsZero_ShouldThrowArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreateMovement(
            movementType: InventoryMovementType.StockIn,
            quantityDelta: 0));
    }

    /// <summary>
    /// Verifies positive-direction movement types reject negative deltas.
    /// </summary>
    [Fact]
    public void Constructor_ForPositiveDirectionTypes_WithNegativeDelta_ShouldThrowInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => CreateMovement(
            movementType: InventoryMovementType.StockIn,
            quantityDelta: -1));

        Assert.Throws<InvalidOperationException>(() => CreateMovement(
            movementType: InventoryMovementType.RefundIn,
            quantityDelta: -1));
    }

    /// <summary>
    /// Verifies negative-direction movement types reject positive deltas.
    /// </summary>
    [Fact]
    public void Constructor_ForNegativeDirectionTypes_WithPositiveDelta_ShouldThrowInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() => CreateMovement(
            movementType: InventoryMovementType.StockOut,
            quantityDelta: +1));

        Assert.Throws<InvalidOperationException>(() => CreateMovement(
            movementType: InventoryMovementType.SaleOut,
            quantityDelta: +1));
    }

    /// <summary>
    /// Verifies adjustment movements require a reason code but may be positive or negative.
    /// </summary>
    [Fact]
    public void Constructor_ForAdjustment_WithOrWithoutReason_ShouldEnforceReasonOnly()
    {
        InventoryMovement positiveAdjustment = CreateMovement(
            movementType: InventoryMovementType.Adjustment,
            quantityDelta: +4,
            reasonCode: " recount ");

        InventoryMovement negativeAdjustment = CreateMovement(
            movementType: InventoryMovementType.Adjustment,
            quantityDelta: -2,
            reasonCode: " damage ");

        Assert.Equal("recount", positiveAdjustment.ReasonCode);
        Assert.Equal("damage", negativeAdjustment.ReasonCode);

        Assert.Throws<ArgumentException>(() => CreateMovement(
            movementType: InventoryMovementType.Adjustment,
            quantityDelta: +1,
            reasonCode: " "));
    }

    /// <summary>
    /// Verifies source metadata and optional identifiers are trimmed and normalized.
    /// </summary>
    [Fact]
    public void Constructor_WhenOptionalFieldsProvided_ShouldNormalizeWhitespace()
    {
        InventoryMovement movement = new(
            id: "move-1",
            branchId: " branch-1 ",
            productId: " product-1 ",
            productVariantId: " variant-1 ",
            movementType: InventoryMovementType.StockIn,
            quantityDelta: 5,
            reasonCode: null,
            sourceDocumentType: " sale ",
            sourceDocumentId: " sale-1 ",
            occurredAtUtc: DateTime.UtcNow);

        Assert.Equal("branch-1", movement.BranchId);
        Assert.Equal("product-1", movement.ProductId);
        Assert.Equal("variant-1", movement.ProductVariantId);
        Assert.Equal("sale", movement.SourceDocumentType);
        Assert.Equal("sale-1", movement.SourceDocumentId);
    }

    /// <summary>
    /// Verifies unsupported movement types are rejected.
    /// </summary>
    [Fact]
    public void Constructor_WhenMovementTypeUnsupported_ShouldThrowArgumentOutOfRangeException()
    {
        InventoryMovementType unsupported = (InventoryMovementType)999;

        Assert.Throws<ArgumentOutOfRangeException>(() => CreateMovement(
            movementType: unsupported,
            quantityDelta: +1));
    }

    private static InventoryMovement CreateMovement(
        InventoryMovementType movementType,
        int quantityDelta,
        string? reasonCode = null)
    {
        return new InventoryMovement(
            id: Guid.NewGuid().ToString("N"),
            branchId: "branch-1",
            productId: "product-1",
            productVariantId: null,
            movementType: movementType,
            quantityDelta: quantityDelta,
            reasonCode: reasonCode,
            sourceDocumentType: null,
            sourceDocumentId: null,
            occurredAtUtc: DateTime.UtcNow);
    }
}
