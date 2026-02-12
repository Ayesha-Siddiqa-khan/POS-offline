// -----------------------------------------------------------------------------
// File: Domain/UserAndAppSettingEntityTests.cs
// Purpose: Verifies User and AppSetting domain behavior and guard clauses.
// Scope: Step 37 domain test coverage for user/settings entities.
// -----------------------------------------------------------------------------

using POS.Domain.Entities;
using POS.Domain.Enums;
using Xunit;

namespace POS.Tests.Domain;

/// <summary>
/// Tests for <see cref="User"/> and <see cref="AppSetting"/>.
/// </summary>
public sealed class UserAndAppSettingEntityTests
{
    /// <summary>
    /// Verifies user constructor normalizes text and assigns initial values.
    /// </summary>
    [Fact]
    public void UserConstructor_WhenValid_ShouldNormalizeAndAssignState()
    {
        var createdAtLocal = new DateTime(2026, 2, 12, 10, 0, 0, DateTimeKind.Local);

        var user = new User(
            id: " user-1 ",
            username: " cashier1 ",
            displayName: " Cashier One ",
            passwordHash: " hash-1 ",
            role: RoleType.Cashier,
            isActive: true,
            createdAtUtc: createdAtLocal);

        Assert.Equal("user-1", user.Id);
        Assert.Equal("cashier1", user.Username);
        Assert.Equal("Cashier One", user.DisplayName);
        Assert.Equal("hash-1", user.PasswordHash);
        Assert.Equal(RoleType.Cashier, user.Role);
        Assert.True(user.IsActive);
        Assert.Equal(createdAtLocal.ToUniversalTime(), user.CreatedAtUtc);
        Assert.Equal(createdAtLocal.ToUniversalTime(), user.UpdatedAtUtc);
    }

    /// <summary>
    /// Verifies user mutation methods update fields, role, active state, and timestamp.
    /// </summary>
    [Fact]
    public void UserMethods_WhenMutated_ShouldUpdateExpectedState()
    {
        var createdAtUtc = new DateTime(2026, 2, 12, 10, 0, 0, DateTimeKind.Utc);
        var updatedAtUtc = new DateTime(2026, 2, 12, 11, 0, 0, DateTimeKind.Utc);

        var user = new User(
            id: "user-1",
            username: "cashier1",
            displayName: "Cashier One",
            passwordHash: "hash-1",
            role: RoleType.Cashier,
            isActive: true,
            createdAtUtc: createdAtUtc);

        user.ChangeUsername("manager1");
        user.Rename("Manager One");
        user.ChangePasswordHash("hash-2");
        user.ChangeRole(RoleType.Manager);
        user.Deactivate(updatedAtUtc);
        user.Activate(updatedAtUtc.AddMinutes(1));

        Assert.Equal("manager1", user.Username);
        Assert.Equal("Manager One", user.DisplayName);
        Assert.Equal("hash-2", user.PasswordHash);
        Assert.Equal(RoleType.Manager, user.Role);
        Assert.True(user.IsActive);
        Assert.Equal(updatedAtUtc.AddMinutes(1), user.UpdatedAtUtc);
    }

    /// <summary>
    /// Verifies user constructor and mutation methods enforce required text inputs.
    /// </summary>
    [Fact]
    public void User_WhenRequiredFieldsMissing_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new User(
            id: "user-1",
            username: " ",
            displayName: "Name",
            passwordHash: "hash",
            role: RoleType.Cashier));

        var user = new User(
            id: "user-1",
            username: "cashier1",
            displayName: "Name",
            passwordHash: "hash",
            role: RoleType.Cashier);

        Assert.Throws<ArgumentException>(() => user.ChangeUsername(" "));
        Assert.Throws<ArgumentException>(() => user.Rename(" "));
        Assert.Throws<ArgumentException>(() => user.ChangePasswordHash(" "));
    }

    /// <summary>
    /// Verifies app-setting constructor normalizes scope and optional scope ID.
    /// </summary>
    [Fact]
    public void AppSettingConstructor_WhenValid_ShouldNormalizeValues()
    {
        var createdAtLocal = new DateTime(2026, 2, 12, 12, 30, 0, DateTimeKind.Local);

        var setting = new AppSetting(
            id: " setting-1 ",
            scope: " GLOBAL ",
            scopeId: " scope-1 ",
            key: " currency.code ",
            value: " USD ",
            createdAtUtc: createdAtLocal);

        Assert.Equal("setting-1", setting.Id);
        Assert.Equal("global", setting.Scope);
        Assert.Equal("scope-1", setting.ScopeId);
        Assert.Equal("currency.code", setting.Key);
        Assert.Equal("USD", setting.Value);
        Assert.Equal(createdAtLocal.ToUniversalTime(), setting.CreatedAtUtc);
    }

    /// <summary>
    /// Verifies app-setting value updates and tracks update timestamps.
    /// </summary>
    [Fact]
    public void AppSetting_SetValue_WhenCalled_ShouldUpdateValueAndTimestamp()
    {
        var setting = new AppSetting(
            id: "setting-1",
            scope: "global",
            scopeId: null,
            key: "receipt.footer",
            value: "Thank you.");

        var updatedAtUtc = new DateTime(2026, 2, 12, 14, 0, 0, DateTimeKind.Utc);
        setting.SetValue(" Visit Again ", updatedAtUtc);

        Assert.Equal("Visit Again", setting.Value);
        Assert.Equal(updatedAtUtc, setting.UpdatedAtUtc);
    }

    /// <summary>
    /// Verifies app-setting constructor and value updates enforce required text fields.
    /// </summary>
    [Fact]
    public void AppSetting_WhenRequiredFieldsMissing_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new AppSetting(
            id: "setting-1",
            scope: " ",
            scopeId: null,
            key: "receipt.footer",
            value: "Thanks"));

        var setting = new AppSetting(
            id: "setting-1",
            scope: "global",
            scopeId: null,
            key: "receipt.footer",
            value: "Thanks");

        Assert.Throws<ArgumentException>(() => setting.SetValue(" "));
    }
}
