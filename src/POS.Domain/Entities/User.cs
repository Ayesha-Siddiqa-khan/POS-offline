// -----------------------------------------------------------------------------
// File: Entities/User.cs
// Purpose: Represents an application user with role and local credential hash.
// Scope: Step 3 user/role domain modeling.
// -----------------------------------------------------------------------------

using POS.Domain.Common;
using POS.Domain.Enums;

namespace POS.Domain.Entities;

/// <summary>
/// POS user entity with role and activation state.
/// </summary>
public sealed class User : EntityBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="User"/> class.
    /// </summary>
    /// <param name="id">Stable user ID.</param>
    /// <param name="username">Unique username.</param>
    /// <param name="displayName">User display name.</param>
    /// <param name="passwordHash">Hashed credential value.</param>
    /// <param name="role">Assigned role.</param>
    /// <param name="isActive">Initial active state.</param>
    /// <param name="createdAtUtc">Optional creation timestamp in UTC.</param>
    public User(
        string id,
        string username,
        string displayName,
        string passwordHash,
        RoleType role,
        bool isActive = true,
        DateTime? createdAtUtc = null)
        : base(id, createdAtUtc)
    {
        Username = EnsureRequiredText(username, nameof(username));
        DisplayName = EnsureRequiredText(displayName, nameof(displayName));
        PasswordHash = EnsureRequiredText(passwordHash, nameof(passwordHash));
        Role = role;
        IsActive = isActive;
    }

    /// <summary>
    /// Gets username.
    /// </summary>
    public string Username { get; private set; }

    /// <summary>
    /// Gets display name.
    /// </summary>
    public string DisplayName { get; private set; }

    /// <summary>
    /// Gets password hash.
    /// </summary>
    public string PasswordHash { get; private set; }

    /// <summary>
    /// Gets assigned role.
    /// </summary>
    public RoleType Role { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the user is active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Renames the display name.
    /// </summary>
    /// <param name="displayName">New display name.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Rename(string displayName, DateTime? updatedAtUtc = null)
    {
        DisplayName = EnsureRequiredText(displayName, nameof(displayName));
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Changes username.
    /// </summary>
    /// <param name="username">New username.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void ChangeUsername(string username, DateTime? updatedAtUtc = null)
    {
        Username = EnsureRequiredText(username, nameof(username));
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Changes credential hash value.
    /// </summary>
    /// <param name="passwordHash">New password hash.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void ChangePasswordHash(string passwordHash, DateTime? updatedAtUtc = null)
    {
        PasswordHash = EnsureRequiredText(passwordHash, nameof(passwordHash));
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Changes assigned role.
    /// </summary>
    /// <param name="role">New role.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void ChangeRole(RoleType role, DateTime? updatedAtUtc = null)
    {
        Role = role;
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Marks the user as active.
    /// </summary>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Activate(DateTime? updatedAtUtc = null)
    {
        IsActive = true;
        Touch(updatedAtUtc);
    }

    /// <summary>
    /// Marks the user as inactive.
    /// </summary>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void Deactivate(DateTime? updatedAtUtc = null)
    {
        IsActive = false;
        Touch(updatedAtUtc);
    }
}