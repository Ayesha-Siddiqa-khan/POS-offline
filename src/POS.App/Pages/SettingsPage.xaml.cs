// -----------------------------------------------------------------------------
// File: Pages/SettingsPage.xaml.cs
// Purpose: Placeholder settings navigation logic.
// Scope: Step 2 route skeleton only.
// -----------------------------------------------------------------------------

using POS.App.Navigation;
using POS.App.ViewModels;

namespace POS.App.Pages;

/// <summary>
/// Placeholder settings page for shell route verification.
/// </summary>
public partial class SettingsPage : ContentPage
{
    private readonly SettingsPageViewModel _viewModel;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingsPage"/> class.
    /// </summary>
    /// <param name="viewModel">Page view model.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="viewModel"/> is <see langword="null"/>.</exception>
    public SettingsPage(SettingsPageViewModel viewModel)
    {
        _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        BindingContext = _viewModel;
    }

    /// <summary>
    /// Sets keyboard focus to the primary navigation action.
    /// </summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            await _viewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Settings Error", ex.Message, "OK");
        }

        try
        {
            BackToPosButton.Focus();
        }
        catch
        {
            // Focus failures should not block page rendering.
        }
    }

    /// <summary>
    /// Navigates to the POS placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnBackToPosClicked(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync(Routes.PosAbsolute);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Navigates back to the login placeholder page.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnGoToLoginClicked(object? sender, EventArgs e)
    {
        try
        {
            await _viewModel.SignOutAsync();
            await Shell.Current.GoToAsync(Routes.LoginAbsolute);
        }
        catch (Exception ex)
        {
            await DisplayAlert("Navigation Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Saves current settings values.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        try
        {
            await _viewModel.SaveAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Settings Error", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Creates a local backup of SQLite files.
    /// </summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="e">The event arguments.</param>
    private async void OnCreateBackupClicked(object? sender, EventArgs e)
    {
        try
        {
            string? backupDirectory = await _viewModel.CreateBackupAsync();
            if (string.IsNullOrWhiteSpace(backupDirectory))
            {
                return;
            }

            await DisplayAlert("Backup Created", $"Saved to:\n{backupDirectory}", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Backup Error", ex.Message, "OK");
        }
    }
}
