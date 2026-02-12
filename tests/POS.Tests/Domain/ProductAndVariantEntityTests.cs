// -----------------------------------------------------------------------------
// File: Domain/ProductAndVariantEntityTests.cs
// Purpose: Verifies Product and ProductVariant domain behavior and guard clauses.
// Scope: Step 35 domain test coverage for catalog entities.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;
using POS.Domain.ValueObjects;
using Xunit;

namespace POS.Tests.Domain;

/// <summary>
/// Tests for <see cref="Product"/> and <see cref="ProductVariant"/>.
/// </summary>
public sealed class ProductAndVariantEntityTests
{
    /// <summary>
    /// Verifies product constructor and update methods normalize and persist expected values.
    /// </summary>
    [Fact]
    public void Product_WhenUpdated_ShouldReflectExpectedState()
    {
        var product = new Product(
            id: "product-1",
            sku: " SKU-1 ",
            name: " Milk ",
            categoryId: " category-1 ",
            basePrice: new Money(150, "USD"),
            taxCode: " VAT ");

        product.ChangeSku("SKU-2");
        product.Rename("Milk 2%");
        product.ReassignCategory("category-2");
        product.ChangeBasePrice(new Money(175, "USD"));
        product.SetTaxCode(" VAT-REDUCED ");
        product.Deactivate();
        product.Activate();

        Assert.Equal("SKU-2", product.Sku);
        Assert.Equal("Milk 2%", product.Name);
        Assert.Equal("category-2", product.CategoryId);
        Assert.Equal(175, product.BasePrice.MinorAmount);
        Assert.Equal("VAT-REDUCED", product.TaxCode);
        Assert.True(product.IsActive);
    }

    /// <summary>
    /// Verifies product base price cannot be set to a negative value.
    /// </summary>
    [Fact]
    public void Product_ChangeBasePrice_WhenNegative_ShouldThrowArgumentOutOfRangeException()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(150, "USD"));

        Assert.Throws<ArgumentOutOfRangeException>(() => product.ChangeBasePrice(new Money(-1, "USD")));
    }

    /// <summary>
    /// Verifies clearing tax code via whitespace results in null.
    /// </summary>
    [Fact]
    public void Product_SetTaxCode_WhenWhitespace_ShouldClearTaxCode()
    {
        var product = new Product(
            id: "product-1",
            sku: "SKU-1",
            name: "Milk",
            categoryId: "category-1",
            basePrice: new Money(150, "USD"),
            taxCode: "VAT");

        product.SetTaxCode(" ");

        Assert.Null(product.TaxCode);
    }

    /// <summary>
    /// Verifies variant resolves override price when present and base price otherwise.
    /// </summary>
    [Fact]
    public void ProductVariant_ResolvePrice_WhenOverridePresentOrMissing_ShouldReturnExpected()
    {
        var variantWithOverride = new ProductVariant(
            id: "variant-1",
            productId: "product-1",
            sku: "SKU-1-L",
            attribute1Name: "Size",
            attribute1Value: "L",
            attribute2Name: null,
            attribute2Value: null,
            priceOverride: new Money(220, "USD"));

        var variantWithoutOverride = new ProductVariant(
            id: "variant-2",
            productId: "product-1",
            sku: "SKU-1-M",
            attribute1Name: "Size",
            attribute1Value: "M",
            attribute2Name: null,
            attribute2Value: null,
            priceOverride: null);

        Money basePrice = new(200, "USD");

        Assert.Equal(220, variantWithOverride.ResolvePrice(basePrice).MinorAmount);
        Assert.Equal(200, variantWithoutOverride.ResolvePrice(basePrice).MinorAmount);
    }

    /// <summary>
    /// Verifies variant resolve price enforces currency consistency.
    /// </summary>
    [Fact]
    public void ProductVariant_ResolvePrice_WhenCurrencyMismatch_ShouldThrowInvalidOperationException()
    {
        var variant = new ProductVariant(
            id: "variant-1",
            productId: "product-1",
            sku: "SKU-1-L",
            attribute1Name: "Size",
            attribute1Value: "L",
            attribute2Name: null,
            attribute2Value: null,
            priceOverride: new Money(220, "USD"));

        Assert.Throws<InvalidOperationException>(() => variant.ResolvePrice(new Money(200, "EUR")));
    }

    /// <summary>
    /// Verifies variant attribute validation requires name/value pairs together.
    /// </summary>
    [Fact]
    public void ProductVariant_WhenAttributesIncomplete_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new ProductVariant(
            id: "variant-1",
            productId: "product-1",
            sku: "SKU-1-L",
            attribute1Name: "Size",
            attribute1Value: null,
            attribute2Name: null,
            attribute2Value: null));

        var variant = new ProductVariant(
            id: "variant-2",
            productId: "product-1",
            sku: "SKU-1-M",
            attribute1Name: "Size",
            attribute1Value: "M",
            attribute2Name: null,
            attribute2Value: null);

        Assert.Throws<ArgumentException>(() => variant.SetAttributes(
            attribute1Name: null,
            attribute1Value: "Blue",
            attribute2Name: null,
            attribute2Value: null));
    }

    /// <summary>
    /// Verifies variant mutation methods update state and enforce guard clauses.
    /// </summary>
    [Fact]
    public void ProductVariant_WhenMutated_ShouldUpdateExpectedState()
    {
        var variant = new ProductVariant(
            id: "variant-1",
            productId: "product-1",
            sku: " SKU-1-L ",
            attribute1Name: "Size",
            attribute1Value: "L",
            attribute2Name: "Color",
            attribute2Value: "Red");

        variant.ChangeSku("SKU-1-XL");
        variant.SetAttributes("Size", "XL", "Color", "Blue");
        variant.SetPriceOverride(new Money(240, "USD"));
        variant.Deactivate();
        variant.Activate();
        variant.SetPriceOverride(null);

        Assert.Equal("SKU-1-XL", variant.Sku);
        Assert.Equal("Size", variant.Attribute1Name);
        Assert.Equal("XL", variant.Attribute1Value);
        Assert.Equal("Color", variant.Attribute2Name);
        Assert.Equal("Blue", variant.Attribute2Value);
        Assert.True(variant.IsActive);
        Assert.Null(variant.PriceOverride);
    }

    /// <summary>
    /// Verifies variant price override cannot be negative.
    /// </summary>
    [Fact]
    public void ProductVariant_SetPriceOverride_WhenNegative_ShouldThrowArgumentOutOfRangeException()
    {
        var variant = new ProductVariant(
            id: "variant-1",
            productId: "product-1",
            sku: "SKU-1-L",
            attribute1Name: "Size",
            attribute1Value: "L",
            attribute2Name: null,
            attribute2Value: null);

        Assert.Throws<ArgumentOutOfRangeException>(() => variant.SetPriceOverride(new Money(-1, "USD")));
    }
}
