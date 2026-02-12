// -----------------------------------------------------------------------------
// File: Entities/Customer.cs
// Purpose: Represents optional customer profile details for POS transactions.
// Scope: Step 3 optional customer domain modeling.
// -----------------------------------------------------------------------------

using POS.Domain.Common;

namespace POS.Domain.Entities;

/// <summary>
/// Optional customer entity used for receipt lookup and loyalty extensions.
/// </summary>
public sealed class Customer : EntityBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Customer"/> class.
    /// </summary>
    /// <param name="id">Stable customer ID.</param>
    /// <param name="displayName">Display name for receipts/search.</param>
    /// <param name="phone">Optional phone number.</param>
    /// <param name="email">Optional email address.</param>
    /// <param name="createdAtUtc">Optional creation timestamp in UTC.</param>
    public Customer(
        string id,
        string displayName,
        string? phone = null,
        string? email = null,
        DateTime? createdAtUtc = null)
        : base(id, createdAtUtc)
    {
        DisplayName = EnsureRequiredText(displayName, nameof(displayName));
        Phone = NormalizePhone(phone);
        Email = NormalizeEmail(email);
    }

    /// <summary>
    /// Gets customer display name.
    /// </summary>
    public string DisplayName { get; private set; }

    /// <summary>
    /// Gets optional customer phone number.
    /// </summary>
    public string? Phone { get; private set; }

    /// <summary>
    /// Gets optional customer email address.
    /// </summary>
    public string? Email { get; private set; }

    /// <summary>
    /// Renames customer display name.
    /// </summary>
    /// <param name="displayName">New display name.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Rename(string displayName, DateTime? updatedAtUtc = null)
    {
        DisplayName = EnsureRequiredText(displayName, nameof(displayName));
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Updates optional customer phone.
    /// </summary>
    /// <param name="phone">Phone number or null to clear.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void SetPhone(string? phone, DateTime? updatedAtUtc = null)
    {
        Phone = NormalizePhone(phone);
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Updates optional customer email.
    /// </summary>
    /// <param name="email">Email value or null to clear.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void SetEmail(string? email, DateTime? updatedAtUtc = null)
    {
        Email = NormalizeEmail(email);
        Touch(updatedAtUtc);
    }

    private static string? NormalizePhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        string trimmed = phone.Trim();
        if (trimmed.Length < 6 || trimmed.Length > 24)
        {
            throw new ArgumentOutOfRangeException(nameof(phone), "Phone length must be between 6 and 24 characters.");
        }

        return trimmed;
    }

    private static string? NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        string trimmed = email.Trim();
        if (!trimmed.Contains('@', StringComparison.Ordinal))
        {
            throw new ArgumentException("Email address format is invalid.", nameof(email));
        }

        return trimmed;
    }
}