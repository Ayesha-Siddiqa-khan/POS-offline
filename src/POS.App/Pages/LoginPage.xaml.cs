// -----------------------------------------------------------------------------
// File: Pages/LoginPage.xaml.cs
// Purpose: Placeholder login interaction logic for Step 2 route validation.
// Scope: Navigation-only behavior with no authentication logic yet.
// -----------------------------------------------------------------------------

using POS.App.Navigation;
using POS.App.ViewModels;

namespace POS.App.Pages;

/// <summary>
/// Placeholder login page for Shell navigation testing.
/// </summary>
public partial class LoginPage : ContentPage
{
    private readonly LoginPageViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoginPage"/> class.
    /// </summary>
    /// <param name="viewModel">Page view model instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModel"/> is <see langword="null"/>.</exception>
    public LoginPage(LoginPageViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        BindingContext = _viewModel;
    }

    /// <summary>
    /// Sets the initial keyboard focus when the page appears.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            UsernameEntry.Focus();
        }
        catch
        {
            // Focus failures should not block rendering.
        }
    }

    /// <summary>
    /// Navigates from login to POS placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The click event arguments.</param>
    private async void OnContinueClicked(object? sender, EventArgs e)
    {
        try
        {
            bool isSignedIn = await _viewModel.SignInAsync();
            if (!isSignedIn)
            {
                return;
            }

            await Shell.Current.GoToAsync(Routes.PosAbsolute);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Sign-in Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Navigates from login to settings placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The click event arguments.</param>
    private async void OnGoToSettingsClicked(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(Routes.SettingsAbsolute);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", ex.Message, "OK");
        }
    }
}
