// -----------------------------------------------------------------------------
// File: Entities/Product.cs
// Purpose: Represents a sellable catalog product.
// Scope: Step 3 catalog and pricing domain modeling.
// -----------------------------------------------------------------------------

using POS.Domain.Common;
using POS.Domain.ValueObjects;

namespace POS.Domain.Entities;

/// <summary>
/// Product entity representing a base sellable item.
/// </summary>
public sealed class Product : EntityBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Product"/> class.
    /// </summary>
    /// <param name="id">Stable product ID.</param>
    /// <param name="sku">Unique product SKU.</param>
    /// <param name="name">Product display name.</param>
    /// <param name="categoryId">Category ID this product belongs to.</param>
    /// <param name="basePrice">Default product price.</param>
    /// <param name="taxCode">Optional default tax code.</param>
    /// <param name="isActive">Initial active state.</param>
    /// <param name="createdAtUtc">Optional creation timestamp in UTC.</param>
    public Product(
        string id,
        string sku,
        string name,
        string categoryId,
        Money basePrice,
        string? taxCode = null,
        bool isActive = true,
        DateTime? createdAtUtc = null)
        : base(id, createdAtUtc)
    {
        Sku = EnsureRequiredText(sku, nameof(sku));
        Name = EnsureRequiredText(name, nameof(name));
        CategoryId = EnsureRequiredText(categoryId, nameof(categoryId));

        if (basePrice.MinorAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(basePrice), "Base price cannot be negative.");
        }

        BasePrice = basePrice;
        TaxCode = string.IsNullOrWhiteSpace(taxCode) ? null : taxCode.Trim();
        IsActive = isActive;
    }

    /// <summary>
    /// Gets product SKU.
    /// </summary>
    public string Sku { get; private set; }

    /// <summary>
    /// Gets product name.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets category ID.
    /// </summary>
    public string CategoryId { get; private set; }

    /// <summary>
    /// Gets default base price.
    /// </summary>
    public Money BasePrice { get; private set; }

    /// <summary>
    /// Gets optional default tax code.
    /// </summary>
    public string? TaxCode { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the product is active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Renames the product.
    /// </summary>
    /// <param name="name">New product name.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Rename(string name, DateTime? updatedAtUtc = null)
    {
        Name = EnsureRequiredText(name, nameof(name));
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Changes product SKU.
    /// </summary>
    /// <param name="sku">New SKU.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void ChangeSku(string sku, DateTime? updatedAtUtc = null)
    {
        Sku = EnsureRequiredText(sku, nameof(sku));
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Reassigns product to a category.
    /// </summary>
    /// <param name="categoryId">Target category ID.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void ReassignCategory(string categoryId, DateTime? updatedAtUtc = null)
    {
        CategoryId = EnsureRequiredText(categoryId, nameof(categoryId));
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Changes default base price.
    /// </summary>
    /// <param name="basePrice">New default price.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void ChangeBasePrice(Money basePrice, DateTime? updatedAtUtc = null)
    {
        if (basePrice.MinorAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(basePrice), "Base price cannot be negative.");
        }

        BasePrice = basePrice;
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Sets or clears default tax code.
    /// </summary>
    /// <param name="taxCode">Tax code or null to clear.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void SetTaxCode(string? taxCode, DateTime? updatedAtUtc = null)
    {
        TaxCode = string.IsNullOrWhiteSpace(taxCode) ? null : taxCode.Trim();
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Marks product as active.
    /// </summary>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Activate(DateTime? updatedAtUtc = null)
    {
        IsActive = true;
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Marks product as inactive.
    /// </summary>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Deactivate(DateTime? updatedAtUtc = null)
    {
        IsActive = false;
        Touch(updatedAtUtc);
    }
}