// -----------------------------------------------------------------------------
// File: Services/SettingsService.cs
// Purpose: SQLite-backed app settings service.
// Scope: Step 7 foundational settings infrastructure only.
// -----------------------------------------------------------------------------

using System.Globalization;
using POS.Application.Abstractions;
using POS.Domain.Entities;
using POS.Domain.ValueObjects;
using POS.Infrastructure.Data;
using POS.Infrastructure.Data.Rows;

namespace POS.Infrastructure.Services;

/// <summary>
/// Provides scope-aware setting reads/writes from local SQLite storage.
/// </summary>
public sealed class SettingsService : ISettingsService
{
    private const string GlobalScope = "global";
    private const string DefaultCurrencyCode = "USD";

    private const string CurrencyCodeKey = "currency.code";
    private const string DefaultTaxCodeKey = "tax.default.code";
    private const string DefaultTaxRateBpsKey = "tax.default.rate_bps";
    private const string DefaultTaxInclusiveKey = "tax.default.inclusive";

    private readonly ISqliteConnectionFactory _connectionFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsService"/> class.
    /// </summary>
    /// <param name="connectionFactory">SQLite connection factory.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="connectionFactory"/> is <see langword="null"/>.</exception>
    public SettingsService(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    /// <inheritdoc />
    public async Task<AppSetting?> GetAsync(
        string scope,
        string? scopeId,
        string key,
        CancellationToken cancellationToken = default)
    {
        string normalizedScope = NormalizeScope(scope);
        string normalizedKey = EnsureRequired(key, nameof(key));
        string? normalizedScopeId = string.IsNullOrWhiteSpace(scopeId) ? null : scopeId.Trim();

        cancellationToken.ThrowIfCancellationRequested();
        SQLite.SQLiteAsyncConnection connection = await _connectionFactory
            .GetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        List<AppSettingRow> rows = await connection.QueryAsync<AppSettingRow>(
            @"SELECT *
                FROM app_settings
               WHERE scope = ?
                 AND ifnull(scope_id, '') = ifnull(?, '')
                 AND key = ?
               LIMIT 1;",
            normalizedScope,
            normalizedScopeId,
            normalizedKey).ConfigureAwait(false);

        AppSettingRow? row = rows.Count > 0 ? rows[0] : null;
        if (row is null)
        {
            return null;
        }

        DateTime createdAt = ParseUtc(row.CreatedAtUtc);
        return new AppSetting(row.Id, row.Scope, row.ScopeId, row.Key, row.Value, createdAt);
    }

    /// <inheritdoc />
    public async Task SetAsync(AppSetting setting, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(setting);

        string normalizedScope = NormalizeScope(setting.Scope);
        string normalizedKey = EnsureRequired(setting.Key, nameof(setting.Key));
        string normalizedValue = EnsureRequired(setting.Value, nameof(setting.Value));
        string? normalizedScopeId = string.IsNullOrWhiteSpace(setting.ScopeId) ? null : setting.ScopeId.Trim();

        cancellationToken.ThrowIfCancellationRequested();
        SQLite.SQLiteAsyncConnection connection = await _connectionFactory
            .GetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        List<AppSettingRow> existing = await connection.QueryAsync<AppSettingRow>(
            @"SELECT *
                FROM app_settings
               WHERE scope = ?
                 AND ifnull(scope_id, '') = ifnull(?, '')
                 AND key = ?
               LIMIT 1;",
            normalizedScope,
            normalizedScopeId,
            normalizedKey).ConfigureAwait(false);

        string timestamp = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        if (existing.Count == 0)
        {
            await connection.ExecuteAsync(
                @"INSERT INTO app_settings (
                      id, scope, scope_id, key, value, created_at_utc, updated_at_utc
                  ) VALUES (?, ?, ?, ?, ?, ?, ?);",
                setting.Id,
                normalizedScope,
                normalizedScopeId,
                normalizedKey,
                normalizedValue,
                timestamp,
                timestamp).ConfigureAwait(false);

            return;
        }

        AppSettingRow current = existing[0];
        await connection.ExecuteAsync(
            @"UPDATE app_settings
                 SET value = ?,
                     updated_at_utc = ?
               WHERE id = ?;",
            normalizedValue,
            timestamp,
            current.Id).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<string> GetCurrencyCodeAsync(CancellationToken cancellationToken = default)
    {
        AppSetting? setting = await GetAsync(GlobalScope, null, CurrencyCodeKey, cancellationToken).ConfigureAwait(false);
        if (setting is null || string.IsNullOrWhiteSpace(setting.Value))
        {
            return DefaultCurrencyCode;
        }

        string normalized = setting.Value.Trim().ToUpperInvariant();
        if (normalized.Length != 3 || !normalized.All(char.IsLetter))
        {
            return DefaultCurrencyCode;
        }

        return normalized;
    }

    /// <inheritdoc />
    public async Task<TaxRule?> GetDefaultTaxRuleAsync(CancellationToken cancellationToken = default)
    {
        Task<AppSetting?> taxCodeTask = GetAsync(GlobalScope, null, DefaultTaxCodeKey, cancellationToken);
        Task<AppSetting?> rateTask = GetAsync(GlobalScope, null, DefaultTaxRateBpsKey, cancellationToken);
        Task<AppSetting?> inclusiveTask = GetAsync(GlobalScope, null, DefaultTaxInclusiveKey, cancellationToken);

        await Task.WhenAll(taxCodeTask, rateTask, inclusiveTask).ConfigureAwait(false);

        string? taxCode = taxCodeTask.Result?.Value?.Trim();
        if (string.IsNullOrWhiteSpace(taxCode))
        {
            return null;
        }

        if (!int.TryParse(rateTask.Result?.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int rateBps))
        {
            return null;
        }

        bool isInclusive = ParseBoolean(inclusiveTask.Result?.Value);
        return new TaxRule(taxCode, rateBps, isInclusive);
    }

    private static string NormalizeScope(string scope)
    {
        string normalized = EnsureRequired(scope, nameof(scope)).ToLowerInvariant();
        if (normalized is not ("global" or "branch" or "register"))
        {
            throw new ArgumentException("Scope must be one of: global, branch, register.", nameof(scope));
        }

        return normalized;
    }

    private static string EnsureRequired(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Value is required.", parameterName);
        }

        return value.Trim();
    }

    private static DateTime ParseUtc(string value)
    {
        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime parsed))
        {
            return parsed.Kind == DateTimeKind.Utc ? parsed : parsed.ToUniversalTime();
        }

        return DateTime.UtcNow;
    }

    private static bool ParseBoolean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        string normalized = value.Trim().ToLowerInvariant();
        return normalized is "1" or "true" or "yes" or "on";
    }
}
