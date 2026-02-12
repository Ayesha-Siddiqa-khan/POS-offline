// -----------------------------------------------------------------------------
// File: DependencyInjection/ServiceCollectionExtensionsTests.cs
// Purpose: Verifies DI extension registration contracts for app/infrastructure.
// Scope: Step 41 dependency-injection registration test coverage.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.DependencyInjection;
using POS.Application.Abstractions;
using POS.Application.DependencyInjection;
using POS.Application.UseCases;
using POS.Infrastructure.Data;
using POS.Infrastructure.DependencyInjection;
using Xunit;

namespace POS.Tests.DependencyInjection;

/// <summary>
/// Tests for DI extension registration behavior.
/// </summary>
public sealed class ServiceCollectionExtensionsTests
{
    /// <summary>
    /// Verifies application-layer extension registers use cases as transient.
    /// </summary>
    [Fact]
    public void AddPosApplication_WhenCalled_ShouldRegisterUseCasesAsTransient()
    {
        var services = new ServiceCollection();

        IServiceCollection result = services.AddPosApplication();

        Assert.Same(services, result);
        AssertDescriptor<CalculateCartTotalsUseCase>(
            services,
            expectedLifetime: ServiceLifetime.Transient);
        AssertDescriptor<ValidateRefundPolicyUseCase>(
            services,
            expectedLifetime: ServiceLifetime.Transient);
    }

    /// <summary>
    /// Verifies application-layer extension rejects null service collections.
    /// </summary>
    [Fact]
    public void AddPosApplication_WhenServicesNull_ShouldThrowArgumentNullException()
    {
        IServiceCollection? services = null;

        Assert.Throws<ArgumentNullException>(() => services!.AddPosApplication());
    }

    /// <summary>
    /// Verifies infrastructure extension registers SQLite options and services as singleton.
    /// </summary>
    [Fact]
    public void AddPosInfrastructure_WhenCalled_ShouldRegisterExpectedSingletons()
    {
        var services = new ServiceCollection();
        string databasePath = Path.Combine("data", "pos-tests.db3");

        IServiceCollection result = services.AddPosInfrastructure(options =>
        {
            options.DatabasePath = databasePath;
        });

        Assert.Same(services, result);

        // SqliteOptions is added as a concrete singleton instance so it can be
        // shared consistently across all infrastructure services.
        ServiceDescriptor optionsDescriptor = AssertDescriptor<SqliteOptions>(
            services,
            expectedLifetime: ServiceLifetime.Singleton);
        var options = Assert.IsType<SqliteOptions>(optionsDescriptor.ImplementationInstance);
        Assert.Equal(databasePath, options.DatabasePath);

        AssertDescriptor<ISqliteConnectionFactory>(services, ServiceLifetime.Singleton);
        AssertDescriptor<IMigrationRunner>(services, ServiceLifetime.Singleton);
        AssertDescriptor<IDatabaseInitializer>(services, ServiceLifetime.Singleton);
        AssertDescriptor<IDatabaseBackupService>(services, ServiceLifetime.Singleton);
        AssertDescriptor<IAuditService>(services, ServiceLifetime.Singleton);
        AssertDescriptor<IAuthService>(services, ServiceLifetime.Singleton);
        AssertDescriptor<ISettingsService>(services, ServiceLifetime.Singleton);
        AssertDescriptor<IProductService>(services, ServiceLifetime.Singleton);
        AssertDescriptor<IInventoryService>(services, ServiceLifetime.Singleton);
        AssertDescriptor<ISalesService>(services, ServiceLifetime.Singleton);
        AssertDescriptor<IReportService>(services, ServiceLifetime.Singleton);
        AssertDescriptor<IReportExportService>(services, ServiceLifetime.Singleton);
        AssertDescriptor<ICartService>(services, ServiceLifetime.Singleton);
        AssertDescriptor<IBarcodeScannerService>(services, ServiceLifetime.Singleton);

        ServiceDescriptor printerDescriptor = AssertDescriptor<IReceiptPrinter>(
            services,
            expectedLifetime: ServiceLifetime.Singleton);
        Assert.NotNull(printerDescriptor.ImplementationFactory);
    }

    /// <summary>
    /// Verifies infrastructure extension rejects invalid SQLite options.
    /// </summary>
    [Fact]
    public void AddPosInfrastructure_WhenSqlitePathInvalid_ShouldThrowInvalidOperationException()
    {
        var services = new ServiceCollection();

        Assert.Throws<InvalidOperationException>(() => services.AddPosInfrastructure(options =>
        {
            options.DatabasePath = " ";
        }));
    }

    /// <summary>
    /// Verifies infrastructure extension rejects null service collections.
    /// </summary>
    [Fact]
    public void AddPosInfrastructure_WhenServicesNull_ShouldThrowArgumentNullException()
    {
        IServiceCollection? services = null;

        Assert.Throws<ArgumentNullException>(() => services!.AddPosInfrastructure());
    }

    private static ServiceDescriptor AssertDescriptor<TService>(
        IServiceCollection services,
        ServiceLifetime expectedLifetime)
    {
        ServiceDescriptor descriptor = Assert.Single(services, static d => d.ServiceType == typeof(TService));
        Assert.Equal(expectedLifetime, descriptor.Lifetime);
        return descriptor;
    }
}
