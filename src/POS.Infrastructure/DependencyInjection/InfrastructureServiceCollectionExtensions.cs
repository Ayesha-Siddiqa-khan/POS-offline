// -----------------------------------------------------------------------------
// File: DependencyInjection/InfrastructureServiceCollectionExtensions.cs
// Purpose: Registers infrastructure-layer services and SQLite configuration.
// Scope: Step 5 infrastructure bootstrap for offline local data access.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions;
using POS.Infrastructure.Data;
using POS.Infrastructure.Security;
using POS.Infrastructure.Services;

namespace POS.Infrastructure.DependencyInjection;

/// <summary>
/// Dependency-injection extension methods for infrastructure services.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Adds infrastructure services required for SQLite data access.
    /// </summary>
    /// <param name="services">DI service collection.</param>
    /// <param name="configure">Optional callback used to configure <see cref="SqliteOptions"/>.</param>
    /// <returns>The same service collection for fluent startup composition.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddPosInfrastructure(
        this IServiceCollection services,
        Action<SqliteOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        SqliteOptions options = new();
        configure?.Invoke(options);
        options.Validate();

        services.AddSingleton(options);
        services.AddSingleton<ISqliteConnectionFactory, SqliteConnectionFactory>();
        services.AddSingleton<IMigrationRunner, MigrationRunner>();
        services.AddSingleton<IDatabaseInitializer, DatabaseInitializer>();
        services.AddSingleton<IDatabaseBackupService, DatabaseBackupService>();
        services.AddSingleton<IAuditService, AuditService>();
        services.AddSingleton<IPasswordHasher, Sha256PasswordHasher>();
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IProductService, ProductService>();
        services.AddSingleton<IInventoryService, InventoryService>();
        services.AddSingleton<ISalesService, SalesService>();
        services.AddSingleton<IReportService, ReportService>();
        services.AddSingleton<IReportExportService, ReportExportService>();
        services.AddSingleton<ICartService, CartService>();
        services.AddSingleton<IBarcodeScannerService, BarcodeScannerService>();
        services.AddSingleton<IReceiptPrinter>(provider =>
            new ReceiptPrinterService(provider.GetRequiredService<SqliteOptions>()));

        return services;
    }
}
