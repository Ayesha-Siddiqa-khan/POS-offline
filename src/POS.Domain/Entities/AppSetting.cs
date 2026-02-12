// -----------------------------------------------------------------------------
// File: Entities/AppSetting.cs
// Purpose: Represents persisted application configuration values.
// Scope: Step 3 settings domain modeling (tax, currency, feature flags).
// -----------------------------------------------------------------------------

using POS.Domain.Common;

namespace POS.Domain.Entities;

/// <summary>
/// Application setting entity scoped by global/branch/register contexts.
/// </summary>
public sealed class AppSetting : EntityBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AppSetting"/> class.
    /// </summary>
    /// <param name="id">Stable setting ID.</param>
    /// <param name="scope">Scope type (for example global/branch/register).</param>
    /// <param name="scopeId">Optional scope entity ID.</param>
    /// <param name="key">Setting key.</param>
    /// <param name="value">Setting value.</param>
    /// <param name="createdAtUtc">Optional creation timestamp in UTC.</param>
    public AppSetting(
        string id,
        string scope,
        string? scopeId,
        string key,
        string value,
        DateTime? createdAtUtc = null)
        : base(id, createdAtUtc)
    {
        Scope = EnsureRequiredText(scope, nameof(scope)).ToLowerInvariant();
        ScopeId = string.IsNullOrWhiteSpace(scopeId) ? null : scopeId.Trim();
        Key = EnsureRequiredText(key, nameof(key));
        Value = EnsureRequiredText(value, nameof(value));
    }

    /// <summary>
    /// Gets scope type.
    /// </summary>
    public string Scope { get; }

    /// <summary>
    /// Gets optional scope ID.
    /// </summary>
    public string? ScopeId { get; }

    /// <summary>
    /// Gets setting key.
    /// </summary>
    public string Key { get; }

    /// <summary>
    /// Gets setting value.
    /// </summary>
    public string Value { get; private set; }

    /// <summary>
    /// Updates setting value.
    /// </summary>
    /// <param name="value">New value.</param>
    /// <param name="updatedAtUtc">Optional update timestamp.</param>
    public void SetValue(string value, DateTime? updatedAtUtc = null)
    {
        Value = EnsureRequiredText(value, nameof(value));
        Touch(updatedAtUtc);
    }
}