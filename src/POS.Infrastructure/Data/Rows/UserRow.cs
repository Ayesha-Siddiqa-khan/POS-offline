// -----------------------------------------------------------------------------
// File: Data/Rows/UserRow.cs
// Purpose: SQLite row mapping for the users table.
// Scope: Step 7 foundational auth infrastructure only.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data.Rows;

/// <summary>
/// SQLite row model for <c>users</c>.
/// </summary>
[Table("users")]
public sealed class UserRow
{
    /// <summary>
    /// Gets or sets stable user identifier.
    /// </summary>
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets username.
    /// </summary>
    [Column("username")]
    [Indexed(Name = "ux_users_username", Unique = true)]
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets display name.
    /// </summary>
    [Column("display_name")]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets stored password hash.
    /// </summary>
    [Column("password_hash")]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets role value.
    /// </summary>
    [Column("role")]
    public int Role { get; set; }

    /// <summary>
    /// Gets or sets active state flag.
    /// </summary>
    [Column("is_active")]
    public int IsActive { get; set; }

    /// <summary>
    /// Gets or sets created timestamp (UTC, round-trip string).
    /// </summary>
    [Column("created_at_utc")]
    public string CreatedAtUtc { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets updated timestamp (UTC, round-trip string).
    /// </summary>
    [Column("updated_at_utc")]
    public string UpdatedAtUtc { get; set; } = string.Empty;
}
