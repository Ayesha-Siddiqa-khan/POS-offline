// -----------------------------------------------------------------------------
// File: ViewModels/NavigationViewModels.cs
// Purpose: Lightweight placeholder view models for Step 2 page registration.
// Scope: Temporary route/navigation scaffolding before feature-specific state.
// -----------------------------------------------------------------------------

using CommunityToolkit.Mvvm.ComponentModel;

namespace POS.App.ViewModels;

/// <summary>
/// Base observable view model for placeholder pages.
/// </summary>
public abstract partial class PageViewModelBase : ObservableObject
{
    /// <summary>
    /// Gets the display title for the page.
    /// </summary>
    public abstract string Title { get; }

    /// <summary>
    /// Gets the display description for the page.
    /// </summary>
    public abstract string Description { get; }
}

/// <summary>
/// Placeholder view model for the login page.
/// </summary>
public sealed partial class LoginPageViewModel : PageViewModelBase
{
    /// <inheritdoc />
    public override string Title => "Login";

    /// <inheritdoc />
    public override string Description => "Authenticate and continue to POS.";
}

/// <summary>
/// Placeholder view model for the POS page.
/// </summary>
public sealed partial class PosPageViewModel : PageViewModelBase
{
    /// <inheritdoc />
    public override string Title => "POS";

    /// <inheritdoc />
    public override string Description => "Main register workspace placeholder.";
}

/// <summary>
/// Placeholder view model for the checkout page.
/// </summary>
public sealed partial class CheckoutPageViewModel : PageViewModelBase
{
    /// <inheritdoc />
    public override string Title => "Checkout";

    /// <inheritdoc />
    public override string Description => "Payment and confirmation placeholder.";
}

/// <summary>
/// Placeholder view model for the inventory page.
/// </summary>
public sealed partial class InventoryPageViewModel : PageViewModelBase
{
    /// <inheritdoc />
    public override string Title => "Inventory";

    /// <inheritdoc />
    public override string Description => "Stock movement placeholder.";
}

/// <summary>
/// Placeholder view model for the reports page.
/// </summary>
public sealed partial class ReportsPageViewModel : PageViewModelBase
{
    /// <inheritdoc />
    public override string Title => "Reports";

    /// <inheritdoc />
    public override string Description => "Sales and inventory reports placeholder.";
}

/// <summary>
/// Placeholder view model for the settings page.
/// </summary>
public sealed partial class SettingsPageViewModel : PageViewModelBase
{
    /// <inheritdoc />
    public override string Title => "Settings";

    /// <inheritdoc />
    public override string Description => "App and register configuration placeholder.";
}