// -----------------------------------------------------------------------------
// File: Data/Rows/AppSettingRow.cs
// Purpose: SQLite row mapping for the app_settings table.
// Scope: Step 7 foundational settings infrastructure only.
// -----------------------------------------------------------------------------

using SQLite;

namespace POS.Infrastructure.Data.Rows;

/// <summary>
/// SQLite row model for <c>app_settings</c>.
/// </summary>
[Table("app_settings")]
public sealed class AppSettingRow
{
    /// <summary>
    /// Gets or sets stable setting identifier.
    /// </summary>
    [PrimaryKey]
    [Column("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets scope value (global/branch/register).
    /// </summary>
    [Column("scope")]
    public string Scope { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets optional scope identifier.
    /// </summary>
    [Column("scope_id")]
    public string? ScopeId { get; set; }

    /// <summary>
    /// Gets or sets setting key.
    /// </summary>
    [Column("key")]
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets setting value.
    /// </summary>
    [Column("value")]
    public string Value { get; set; } = string.Empty;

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
