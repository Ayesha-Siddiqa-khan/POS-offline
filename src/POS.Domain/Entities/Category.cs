// -----------------------------------------------------------------------------
// File: Entities/Category.cs
// Purpose: Represents a product category for catalog organization.
// Scope: Step 3 catalog domain modeling.
// -----------------------------------------------------------------------------

using POS.Domain.Common;

namespace POS.Domain.Entities;

/// <summary>
/// Catalog category entity.
/// </summary>
public sealed class Category : EntityBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Category"/> class.
    /// </summary>
    /// <param name="id">Stable category ID.</param>
    /// <param name="name">Category name.</param>
    /// <param name="description">Optional category description.</param>
    /// <param name="isActive">Initial active state.</param>
    /// <param name="createdAtUtc">Optional creation timestamp in UTC.</param>
    public Category(
        string id,
        string name,
        string? description = null,
        bool isActive = true,
        DateTime? createdAtUtc = null)
        : base(id, createdAtUtc)
    {
        Name = EnsureRequiredText(name, nameof(name));
        Description = description?.Trim();
        IsActive = isActive;
    }

    /// <summary>
    /// Gets the category name.
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Gets the optional category description.
    /// </summary>
    public string? Description { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the category is active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Renames the category.
    /// </summary>
    /// <param name="name">New category name.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Rename(string name, DateTime? updatedAtUtc = null)
    {
        Name = EnsureRequiredText(name, nameof(name));
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Updates category description.
    /// </summary>
    /// <param name="description">New description.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void SetDescription(string? description, DateTime? updatedAtUtc = null)
    {
        Description = description?.Trim();
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Marks the category as active.
    /// </summary>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Activate(DateTime? updatedAtUtc = null)
    {
        IsActive = true;
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Marks the category as inactive.
    /// </summary>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Deactivate(DateTime? updatedAtUtc = null)
    {
        IsActive = false;
        Touch(updatedAtUtc);
    }
}