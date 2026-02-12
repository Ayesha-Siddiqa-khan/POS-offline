// -----------------------------------------------------------------------------
// File: Abstractions/ISettingsService.cs
// Purpose: Declares app-setting and policy retrieval contracts.
// Scope: Step 4 service contract skeletons.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;
using POS.Domain.ValueObjects;

namespace POS.Application.Abstractions;

/// <summary>
/// Provides setting retrieval and update operations.
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// Gets a setting by scope and key.
    /// </summary>
    /// <param name="scope">Scope value (for example global/branch/register).</param>
    /// <param name="scopeId">Optional scoped identifier.</param>
    /// <param name="key">Setting key.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Matching setting, or <see langword="null"/> when absent.</returns>
    Task<AppSetting?> GetAsync(string scope, string? scopeId, string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates or updates a setting.
    /// </summary>
    /// <param name="setting">Setting payload.</param>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>A task that completes when setting is saved.</returns>
    Task SetAsync(AppSetting setting, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the default application currency code.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Normalized 3-letter currency code.</returns>
    Task<string> GetCurrencyCodeAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the default tax rule when configured.
    /// </summary>
    /// <param name="cancellationToken">Operation cancellation token.</param>
    /// <returns>Configured tax rule, or <see langword="null"/> when absent.</returns>
    Task<TaxRule?> GetDefaultTaxRuleAsync(CancellationToken cancellationToken = default);
}