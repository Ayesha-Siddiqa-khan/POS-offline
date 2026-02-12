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

    /// <summary>
    /// Verifies receipt header/footer settings fallback to null and return persisted values.
    /// </summary>
    [Fact]
    public async Task GetReceiptTextSettings_ShouldReturnPersistedValues()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var service = new SettingsService(database.ConnectionFactory);

        Assert.Null(await service.GetReceiptHeaderAsync());
        Assert.Null(await service.GetReceiptFooterAsync());

        await service.SetAsync(new AppSetting(Guid.NewGuid().ToString("N"), "global", null, "receipt.header", "MY STORE"));
        await service.SetAsync(new AppSetting(Guid.NewGuid().ToString("N"), "global", null, "receipt.footer", "Visit Again"));

        Assert.Equal("MY STORE", await service.GetReceiptHeaderAsync());
        Assert.Equal("Visit Again", await service.GetReceiptFooterAsync());
    }

    /// <summary>
    /// Verifies assigned branch/register IDs fallback to defaults and return persisted values.
    /// </summary>
    [Fact]
    public async Task GetAssignmentSettings_ShouldFallbackAndReturnPersistedValues()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        var service = new SettingsService(database.ConnectionFactory);

        Assert.Equal("branch-default", await service.GetAssignedBranchIdAsync());
        Assert.Equal("register-default", await service.GetAssignedRegisterIdAsync());

        string now = DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
        await connection.ExecuteAsync(
            @"INSERT INTO branches (id, code, name, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?);",
            "branch-2",
            "B2",
            "Branch 2",
            1,
            now,
            now);

        await connection.ExecuteAsync(
            @"INSERT INTO registers (id, branch_id, name, device_identifier, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?, ?);",
            "register-3",
            "branch-2",
            "Register 3",
            null,
            1,
            now,
            now);

        await service.SetAsync(new AppSetting(Guid.NewGuid().ToString("N"), "global", null, "assignment.branch_id", "branch-2"));
        await service.SetAsync(new AppSetting(Guid.NewGuid().ToString("N"), "global", null, "assignment.register_id", "register-3"));

        Assert.Equal("branch-2", await service.GetAssignedBranchIdAsync());
        Assert.Equal("register-3", await service.GetAssignedRegisterIdAsync());
    }

    /// <summary>
    /// Verifies invalid assignment values safely fall back to valid default records.
    /// </summary>
    [Fact]
    public async Task GetAssignmentSettings_InvalidConfiguredValues_ShouldFallbackToValidDefaults()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        var service = new SettingsService(database.ConnectionFactory);

        string now = DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
        await connection.ExecuteAsync(
            @"UPDATE app_settings
                 SET value = ?,
                     updated_at_utc = ?
               WHERE scope = ?
                 AND ifnull(scope_id, '') = ''
                 AND key = ?;",
            "missing-branch",
            now,
            "global",
            "assignment.branch_id");

        await connection.ExecuteAsync(
            @"UPDATE app_settings
                 SET value = ?,
                     updated_at_utc = ?
               WHERE scope = ?
                 AND ifnull(scope_id, '') = ''
                 AND key = ?;",
            "missing-register",
            now,
            "global",
            "assignment.register_id");

        Assert.Equal("branch-default", await service.GetAssignedBranchIdAsync());
        Assert.Equal("register-default", await service.GetAssignedRegisterIdAsync());
    }

    /// <summary>
    /// Verifies invalid branch assignment values are rejected at save time.
    /// </summary>
    [Fact]
    public async Task SetAsync_AssignmentBranch_WithUnknownBranch_ShouldThrow()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var service = new SettingsService(database.ConnectionFactory);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SetAsync(new AppSetting(
                Guid.NewGuid().ToString("N"),
                "global",
                null,
                "assignment.branch_id",
                "missing-branch")));
    }

    /// <summary>
    /// Verifies invalid register assignment values are rejected when they do not belong to assigned branch.
    /// </summary>
    [Fact]
    public async Task SetAsync_AssignmentRegister_WithMismatchedBranch_ShouldThrow()
    {
        await using TestDatabaseScope database = await TestDatabaseScope.CreateAsync();
        var connection = await database.GetConnectionAsync();
        var service = new SettingsService(database.ConnectionFactory);

        string now = DateTime.UtcNow.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
        await connection.ExecuteAsync(
            @"INSERT INTO branches (id, code, name, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?);",
            "branch-2",
            "B2",
            "Branch 2",
            1,
            now,
            now);

        await connection.ExecuteAsync(
            @"INSERT INTO registers (id, branch_id, name, device_identifier, is_active, created_at_utc, updated_at_utc)
              VALUES (?, ?, ?, ?, ?, ?, ?);",
            "register-2",
            "branch-2",
            "Register 2",
            null,
            1,
            now,
            now);

        await service.SetAsync(new AppSetting(
            Guid.NewGuid().ToString("N"),
            "global",
            null,
            "assignment.branch_id",
            "branch-2"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.SetAsync(new AppSetting(
                Guid.NewGuid().ToString("N"),
                "global",
                null,
                "assignment.register_id",
                "register-default")));
    }
}
