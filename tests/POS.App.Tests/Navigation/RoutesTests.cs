// -----------------------------------------------------------------------------
// File: Navigation/RoutesTests.cs
// Purpose: Verifies Shell route constants remain consistent and predictable.
// Scope: Step 47 app navigation baseline coverage.
// -----------------------------------------------------------------------------

using POS.App.Navigation;
using Xunit;

namespace POS.App.Tests.Navigation;

/// <summary>
/// Tests for <see cref="Routes"/> constants.
/// </summary>
public sealed class RoutesTests
{
    /// <summary>
    /// Verifies relative route keys match expected canonical values.
    /// </summary>
    [Fact]
    public void RelativeRoutes_ShouldMatchExpectedValues()
    {
        Assert.Equal("login", Routes.Login);
        Assert.Equal("pos", Routes.Pos);
        Assert.Equal("checkout", Routes.Checkout);
        Assert.Equal("inventory", Routes.Inventory);
        Assert.Equal("reports", Routes.Reports);
        Assert.Equal("settings", Routes.Settings);
    }

    /// <summary>
    /// Verifies absolute route values are derived from the matching relative key.
    /// </summary>
    [Fact]
    public void AbsoluteRoutes_ShouldUseDoubleSlashPrefixWithRelativeKey()
    {
        (string Relative, string Absolute)[] pairs =
        [
            (Routes.Login, Routes.LoginAbsolute),
            (Routes.Pos, Routes.PosAbsolute),
            (Routes.Checkout, Routes.CheckoutAbsolute),
            (Routes.Inventory, Routes.InventoryAbsolute),
            (Routes.Reports, Routes.ReportsAbsolute),
            (Routes.Settings, Routes.SettingsAbsolute)
        ];

        foreach ((string relative, string absolute) in pairs)
        {
            Assert.Equal($"//{relative}", absolute);
        }
    }

    /// <summary>
    /// Verifies route keys remain unique and shell-safe (no slash characters).
    /// </summary>
    [Fact]
    public void RelativeRoutes_ShouldBeUniqueAndNotContainSlashCharacters()
    {
        string[] routeKeys =
        [
            Routes.Login,
            Routes.Pos,
            Routes.Checkout,
            Routes.Inventory,
            Routes.Reports,
            Routes.Settings
        ];

        Assert.Equal(routeKeys.Length, routeKeys.Distinct(StringComparer.Ordinal).Count());

        foreach (string routeKey in routeKeys)
        {
            Assert.NotEmpty(routeKey);
            Assert.DoesNotContain('/', routeKey);
            Assert.Equal(routeKey.ToLowerInvariant(), routeKey);
        }
    }
}
