// -----------------------------------------------------------------------------
// File: Infrastructure/CartServiceTests.cs
// Purpose: Validates in-memory cart service behavior.
// Scope: Step 12 cart infrastructure tests.
// -----------------------------------------------------------------------------

using POS.Application.Abstractions;
using POS.Domain.ValueObjects;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="CartService"/>.
/// </summary>
public sealed class CartServiceTests
{
    /// <summary>
    /// Verifies add/update/remove operations recalculate cart totals and counts.
    /// </summary>
    [Fact]
    public async Task CartMutations_ShouldRecalculateSnapshot()
    {
        ICartService service = new CartService();

        CartSnapshot added = await service.AddLineAsync(new CartLineInput(
            ProductId: "product-1",
            ProductVariantId: null,
            Quantity: 2,
            UnitPrice: new Money(500, "USD"),
            TaxCode: "VAT",
            TaxRateBasisPoints: 500,
            IsTaxInclusive: false));

        Assert.Single(added.Lines);
        Assert.Equal(2, added.ItemCount);
        Assert.Equal(1000, added.Subtotal.MinorAmount);
        Assert.Equal(50, added.TaxTotal.MinorAmount);
        Assert.Equal(1050, added.GrandTotal.MinorAmount);

        string lineId = added.Lines[0].LineId;
        CartSnapshot updated = await service.UpdateLineQuantityAsync(lineId, 3);
        Assert.Equal(3, updated.ItemCount);
        Assert.Equal(1500, updated.Subtotal.MinorAmount);
        Assert.Equal(75, updated.TaxTotal.MinorAmount);
        Assert.Equal(1575, updated.GrandTotal.MinorAmount);

        CartSnapshot removed = await service.RemoveLineAsync(lineId);
        Assert.Empty(removed.Lines);
        Assert.Equal(0, removed.ItemCount);
    }

    /// <summary>
    /// Verifies mixed-currency adds are rejected to prevent invalid totals.
    /// </summary>
    [Fact]
    public async Task AddLineAsync_DifferentCurrency_ShouldThrow()
    {
        ICartService service = new CartService();
        await service.AddLineAsync(new CartLineInput(
            ProductId: "product-1",
            ProductVariantId: null,
            Quantity: 1,
            UnitPrice: new Money(500, "USD"),
            TaxCode: "VAT",
            TaxRateBasisPoints: 500,
            IsTaxInclusive: false));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddLineAsync(new CartLineInput(
            ProductId: "product-2",
            ProductVariantId: null,
            Quantity: 1,
            UnitPrice: new Money(400, "EUR"),
            TaxCode: "VAT",
            TaxRateBasisPoints: 500,
            IsTaxInclusive: false)));
    }
}
