// -----------------------------------------------------------------------------
// File: Navigation/Routes.cs
// Purpose: Centralized route constants for .NET MAUI Shell navigation.
// Scope: Step 2 route skeleton used by placeholder pages and AppShell.
// -----------------------------------------------------------------------------

namespace POS.App.Navigation;

/// <summary>
/// Defines strongly-typed route names and absolute route URIs.
/// </summary>
public static class Routes
{
    /// <summary>
    /// Login page route key.
    /// </summary>
    public const string Login = "login";

    /// <summary>
    /// POS register page route key.
    /// </summary>
    public const string Pos = "pos";

    /// <summary>
    /// Checkout page route key.
    /// </summary>
    public const string Checkout = "checkout";

    /// <summary>
    /// Inventory page route key.
    /// </summary>
    public const string Inventory = "inventory";

    /// <summary>
    /// Reports page route key.
    /// </summary>
    public const string Reports = "reports";

    /// <summary>
    /// Settings page route key.
    /// </summary>
    public const string Settings = "settings";

    /// <summary>
    /// Absolute login route.
    /// </summary>
    public const string LoginAbsolute = "//login";

    /// <summary>
    /// Absolute POS route.
    /// </summary>
    public const string PosAbsolute = "//pos";

    /// <summary>
    /// Absolute checkout route.
    /// </summary>
    public const string CheckoutAbsolute = "//checkout";

    /// <summary>
    /// Absolute inventory route.
    /// </summary>
    public const string InventoryAbsolute = "//inventory";

    /// <summary>
    /// Absolute reports route.
    /// </summary>
    public const string ReportsAbsolute = "//reports";

    /// <summary>
    /// Absolute settings route.
    /// </summary>
    public const string SettingsAbsolute = "//settings";
}