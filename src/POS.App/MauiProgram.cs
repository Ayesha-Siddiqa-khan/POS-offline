// -----------------------------------------------------------------------------
// File: MauiProgram.cs
// Purpose: Configures MAUI host, dependency injection, and page registrations.
// Scope: Step 2 scaffolding for Shell route navigation.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Storage;
using POS.App.Pages;
using POS.App.ViewModels;
using POS.Application.DependencyInjection;
using POS.Infrastructure.Data;
using POS.Infrastructure.DependencyInjection;

namespace POS.App;

/// <summary>
/// MAUI app bootstrapper responsible for configuring application services.
/// </summary>
public static class MauiProgram
{
    /// <summary>
    /// Creates and configures the <see cref="MauiApp"/> instance.
    /// </summary>
    /// <returns>The configured MAUI application.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the MAUI app cannot be built.</exception>
    public static MauiApp CreateMauiApp()
    {
        try
        {
            MauiAppBuilder builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    // Default font registration keeps startup deterministic.
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

            RegisterServices(builder.Services);

#if DEBUG
            builder.Logging.AddDebug();
#endif

            MauiApp app = builder.Build();
            InitializeDatabase(app.Services);
            return app;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("MAUI host startup failed during Step 2 initialization.", ex);
        }
    }

    /// <summary>
    /// Registers Shell, pages, and placeholder view models.
    /// </summary>
    /// <param name="services">The service collection to populate.</param>
    private static void RegisterServices(IServiceCollection services)
    {
        services.AddPosApplication();
        services.AddPosInfrastructure(options =>
        {
            string appDataDirectory = FileSystem.Current.AppDataDirectory;
            options.DatabasePath = Path.Combine(appDataDirectory, SqliteOptions.DefaultDatabaseFileName);
        });

        services.AddSingleton<AppShell>();

        services.AddTransient<LoginPage>();
        services.AddTransient<PosPage>();
        services.AddTransient<CheckoutPage>();
        services.AddTransient<InventoryPage>();
        services.AddTransient<ReportsPage>();
        services.AddTransient<SettingsPage>();

        services.AddTransient<LoginPageViewModel>();
        services.AddTransient<PosPageViewModel>();
        services.AddTransient<CheckoutPageViewModel>();
        services.AddTransient<InventoryPageViewModel>();
        services.AddTransient<ReportsPageViewModel>();
        services.AddTransient<SettingsPageViewModel>();
    }

    /// <summary>
    /// Runs one-time database initialization after the host is built.
    /// </summary>
    /// <param name="services">Application service provider.</param>
    private static void InitializeDatabase(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        using IServiceScope scope = services.CreateScope();
        IDatabaseInitializer initializer = scope.ServiceProvider.GetRequiredService<IDatabaseInitializer>();

        try
        {
            initializer.InitializeAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException("Local SQLite initialization failed during app startup.", ex);
        }
    }
}
