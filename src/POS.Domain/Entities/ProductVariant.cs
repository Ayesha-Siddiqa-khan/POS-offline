// -----------------------------------------------------------------------------
// File: Entities/ProductVariant.cs
// Purpose: Represents simple product variant combinations (up to two attributes).
// Scope: Step 3 catalog variant modeling for v1.
// -----------------------------------------------------------------------------

using POS.Domain.Common;
using POS.Domain.ValueObjects;

namespace POS.Domain.Entities;

/// <summary>
/// Product variant entity with at most two attribute dimensions.
/// </summary>
public sealed class ProductVariant : EntityBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ProductVariant"/> class.
    /// </summary>
    /// <param name="id">Stable variant ID.</param>
    /// <param name="productId">Parent product ID.</param>
    /// <param name="sku">Variant SKU.</param>
    /// <param name="attribute1Name">First attribute name (optional).</param>
    /// <param name="attribute1Value">First attribute value (optional).</param>
    /// <param name="attribute2Name">Second attribute name (optional).</param>
    /// <param name="attribute2Value">Second attribute value (optional).</param>
    /// <param name="priceOverride">Optional variant-specific price override.</param>
    /// <param name="isActive">Initial active state.</param>
    /// <param name="createdAtUtc">Optional creation timestamp in UTC.</param>
    public ProductVariant(
        string id,
        string productId,
        string sku,
        string? attribute1Name,
        string? attribute1Value,
        string? attribute2Name,
        string? attribute2Value,
        Money? priceOverride = null,
        bool isActive = true,
        DateTime? createdAtUtc = null)
        : base(id, createdAtUtc)
    {
        ProductId = EnsureRequiredText(productId, nameof(productId));
        Sku = EnsureRequiredText(sku, nameof(sku));

        (Attribute1Name, Attribute1Value) = NormalizeAttribute(attribute1Name, attribute1Value, nameof(attribute1Name), nameof(attribute1Value));
        (Attribute2Name, Attribute2Value) = NormalizeAttribute(attribute2Name, attribute2Value, nameof(attribute2Name), nameof(attribute2Value));

        PriceOverride = priceOverride;
        IsActive = isActive;
    }

    /// <summary>
    /// Gets parent product ID.
    /// </summary>
    public string ProductId { get; }

    /// <summary>
    /// Gets variant SKU.
    /// </summary>
    public string Sku { get; private set; }

    /// <summary>
    /// Gets first attribute name.
    /// </summary>
    public string? Attribute1Name { get; private set; }

    /// <summary>
    /// Gets first attribute value.
    /// </summary>
    public string? Attribute1Value { get; private set; }

    /// <summary>
    /// Gets second attribute name.
    /// </summary>
    public string? Attribute2Name { get; private set; }

    /// <summary>
    /// Gets second attribute value.
    /// </summary>
    public string? Attribute2Value { get; private set; }

    /// <summary>
    /// Gets optional variant-specific price override.
    /// </summary>
    public Money? PriceOverride { get; private set; }

    /// <summary>
    /// Gets a value indicating whether this variant is active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Resolves the effective unit price for this variant.
    /// </summary>
    /// <param name="basePrice">Parent product base price.</param>
    /// <returns>Variant override when present; otherwise product base price.</returns>
    public Money ResolvePrice(Money basePrice)
    {
        if (PriceOverride is null)
        {
            return basePrice;
        }

        PriceOverride.Value.EnsureSameCurrency(basePrice);
        return PriceOverride.Value;
    }

    /// <summary>
    /// Updates variant price override.
    /// </summary>
    /// <param name="priceOverride">Override value or null to clear.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void SetPriceOverride(Money? priceOverride, DateTime? updatedAtUtc = null)
    {
        if (priceOverride is { MinorAmount: < 0 })
        {
            throw new ArgumentOutOfRangeException(nameof(priceOverride), "Price override cannot be negative.");
        }

        PriceOverride = priceOverride;
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Updates variant SKU.
    /// </summary>
    /// <param name="sku">New variant SKU.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void ChangeSku(string sku, DateTime? updatedAtUtc = null)
    {
        Sku = EnsureRequiredText(sku, nameof(sku));
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Updates variant attributes.
    /// </summary>
    /// <param name="attribute1Name">First attribute name.</param>
    /// <param name="attribute1Value">First attribute value.</param>
    /// <param name="attribute2Name">Second attribute name.</param>
    /// <param name="attribute2Value">Second attribute value.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void SetAttributes(
        string? attribute1Name,
        string? attribute1Value,
        string? attribute2Name,
        string? attribute2Value,
        DateTime? updatedAtUtc = null)
    {
        (Attribute1Name, Attribute1Value) = NormalizeAttribute(attribute1Name, attribute1Value, nameof(attribute1Name), nameof(attribute1Value));
        (Attribute2Name, Attribute2Value) = NormalizeAttribute(attribute2Name, attribute2Value, nameof(attribute2Name), nameof(attribute2Value));

        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Marks variant as active.
    /// </summary>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Activate(DateTime? updatedAtUtc = null)
    {
        IsActive = true;
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Marks variant as inactive.
    /// </summary>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Deactivate(DateTime? updatedAtUtc = null)
    {
        IsActive = false;
        Touch(updatedAtUtc);
    }

    private static (string? Name, string? Value) NormalizeAttribute(
        string? name,
        string? value,
        string nameParameter,
        string valueParameter)
    {
        bool hasName = !string.IsNullOrWhiteSpace(name);
        bool hasValue = !string.IsNullOrWhiteSpace(value);

        if (hasName != hasValue)
        {
            throw new ArgumentException("Attribute name and value must be provided together.", hasName ? valueParameter : nameParameter);
        }

        return hasName ? (name!.Trim(), value!.Trim()) : (null, null);
    }
}