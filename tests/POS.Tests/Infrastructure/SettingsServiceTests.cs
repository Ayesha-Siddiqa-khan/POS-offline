// -----------------------------------------------------------------------------
// File: Infrastructure/SettingsServiceTests.cs
// Purpose: Validates SQLite-backed settings behavior and defaults.
// Scope: Step 7 foundational settings infrastructure tests.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;
using POS.Infrastructure.Services;
using Xunit;

namespace POS.Tests.Infrastructure;

/// <summary>
/// Tests for <see cref="SettingsService"/>.
/// </summary>
public sealed class SettingsServiceTests
{
    /// <summary>
    /// Verifies default currency fallback and persisted currency retrieval.
    /// </summary>
    [Fact]
    public async Task GetCurrencyCodeAsync_ShouldFallbackToUsdThenReturnPersistedValue()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var service = new SettingsService(database.ConnectionFactory);

        string defaultCurrency = await service.GetCurrencyCodeAsync();
        Assert.Equal("USD", defaultCurrency);

        var currencySetting = new AppSetting(
            Guid.NewGuid().ToString("N"),
            scope: "global",
            scopeId: null,
            key: "currency.code",
            value: "PKR");

        await service.SetAsync(currencySetting);

        string persistedCurrency = await service.GetCurrencyCodeAsync();
        Assert.Equal("PKR", persistedCurrency);
    }

    /// <summary>
    /// Verifies default tax rule materialization from settings keys.
    /// </summary>
    [Fact]
    public async Task GetDefaultTaxRuleAsync_WithCompleteSettings_ShouldReturnRule()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var service = new SettingsService(database.ConnectionFactory);

        await service.SetAsync(new AppSetting(Guid.NewGuid().ToString("N"), "global", null, "tax.default.code", "VAT"));
        await service.SetAsync(new AppSetting(Guid.NewGuid().ToString("N"), "global", null, "tax.default.rate_bps", "500"));
        await service.SetAsync(new AppSetting(Guid.NewGuid().ToString("N"), "global", null, "tax.default.inclusive", "true"));

        var taxRule = await service.GetDefaultTaxRuleAsync();

        Assert.NotNull(taxRule);
        Assert.Equal("VAT", taxRule!.TaxCode);
        Assert.Equal(500, taxRule.RateBasisPoints);
        Assert.True(taxRule.IsInclusive);
    }
}
