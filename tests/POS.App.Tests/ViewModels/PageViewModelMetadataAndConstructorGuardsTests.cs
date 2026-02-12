// -----------------------------------------------------------------------------
// File: ViewModels/PageViewModelMetadataAndConstructorGuardsTests.cs
// Purpose: Verifies page viewmodel metadata strings and constructor null guards.
// Scope: Step 48 app viewmodel contract coverage.
// -----------------------------------------------------------------------------

using System.Reflection;
using POS.App.ViewModels;
using POS.Application.Abstractions;
using Xunit;

namespace POS.App.Tests.ViewModels;

/// <summary>
/// Tests metadata and constructor guards for page view models.
/// </summary>
public sealed class PageViewModelMetadataAndConstructorGuardsTests
{
    /// <summary>
    /// Verifies <see cref="LoginPageViewModel"/> metadata and constructor guard behavior.
    /// </summary>
    [Fact]
    public void LoginPageViewModel_ShouldExposeExpectedMetadataAndGuardNullDependency()
    {
        var viewModel = new LoginPageViewModel(CreateNoOp<IAuthService>());

        Assert.Equal("Login", viewModel.Title);
        Assert.Equal("Authenticate and continue to POS.", viewModel.Description);

        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => _ = new LoginPageViewModel(null!));

        Assert.Equal("authService", exception.ParamName);
    }

    /// <summary>
    /// Verifies <see cref="PosPageViewModel"/> metadata and constructor guard behavior.
    /// </summary>
    [Fact]
    public void PosPageViewModel_ShouldExposeExpectedMetadataAndGuardNullDependencies()
    {
        var viewModel = new PosPageViewModel(
            CreateNoOp<IProductService>(),
            CreateNoOp<ICartService>(),
            CreateNoOp<ISettingsService>());

        Assert.Equal("POS", viewModel.Title);
        Assert.Equal("Main register workspace.", viewModel.Description);

        AssertConstructorNullGuard(
            "productService",
            () => new PosPageViewModel(
                null!,
                CreateNoOp<ICartService>(),
                CreateNoOp<ISettingsService>()));

        AssertConstructorNullGuard(
            "cartService",
            () => new PosPageViewModel(
                CreateNoOp<IProductService>(),
                null!,
                CreateNoOp<ISettingsService>()));

        AssertConstructorNullGuard(
            "settingsService",
            () => new PosPageViewModel(
                CreateNoOp<IProductService>(),
                CreateNoOp<ICartService>(),
                null!));
    }

    /// <summary>
    /// Verifies <see cref="CheckoutPageViewModel"/> metadata and constructor guard behavior.
    /// </summary>
    [Fact]
    public void CheckoutPageViewModel_ShouldExposeExpectedMetadataAndGuardNullDependencies()
    {
        var viewModel = new CheckoutPageViewModel(
            CreateNoOp<ICartService>(),
            CreateNoOp<ISalesService>(),
            CreateNoOp<IAuthService>(),
            CreateNoOp<ISettingsService>(),
            CreateNoOp<IReceiptPrinter>());

        Assert.Equal("Checkout", viewModel.Title);
        Assert.Equal("Payment and confirmation.", viewModel.Description);

        AssertConstructorNullGuard(
            "cartService",
            () => new CheckoutPageViewModel(
                null!,
                CreateNoOp<ISalesService>(),
                CreateNoOp<IAuthService>(),
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IReceiptPrinter>()));

        AssertConstructorNullGuard(
            "salesService",
            () => new CheckoutPageViewModel(
                CreateNoOp<ICartService>(),
                null!,
                CreateNoOp<IAuthService>(),
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IReceiptPrinter>()));

        AssertConstructorNullGuard(
            "authService",
            () => new CheckoutPageViewModel(
                CreateNoOp<ICartService>(),
                CreateNoOp<ISalesService>(),
                null!,
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IReceiptPrinter>()));

        AssertConstructorNullGuard(
            "settingsService",
            () => new CheckoutPageViewModel(
                CreateNoOp<ICartService>(),
                CreateNoOp<ISalesService>(),
                CreateNoOp<IAuthService>(),
                null!,
                CreateNoOp<IReceiptPrinter>()));

        AssertConstructorNullGuard(
            "receiptPrinter",
            () => new CheckoutPageViewModel(
                CreateNoOp<ICartService>(),
                CreateNoOp<ISalesService>(),
                CreateNoOp<IAuthService>(),
                CreateNoOp<ISettingsService>(),
                null!));
    }

    /// <summary>
    /// Verifies <see cref="InventoryPageViewModel"/> metadata and constructor guard behavior.
    /// </summary>
    [Fact]
    public void InventoryPageViewModel_ShouldExposeExpectedMetadataAndGuardNullDependencies()
    {
        var viewModel = new InventoryPageViewModel(
            CreateNoOp<IInventoryService>(),
            CreateNoOp<IProductService>(),
            CreateNoOp<ISettingsService>(),
            CreateNoOp<IAuthService>(),
            CreateNoOp<IAuditService>());

        Assert.Equal("Inventory", viewModel.Title);
        Assert.Equal("Stock lookup and adjustments.", viewModel.Description);

        AssertConstructorNullGuard(
            "inventoryService",
            () => new InventoryPageViewModel(
                null!,
                CreateNoOp<IProductService>(),
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IAuthService>(),
                CreateNoOp<IAuditService>()));

        AssertConstructorNullGuard(
            "productService",
            () => new InventoryPageViewModel(
                CreateNoOp<IInventoryService>(),
                null!,
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IAuthService>(),
                CreateNoOp<IAuditService>()));

        AssertConstructorNullGuard(
            "settingsService",
            () => new InventoryPageViewModel(
                CreateNoOp<IInventoryService>(),
                CreateNoOp<IProductService>(),
                null!,
                CreateNoOp<IAuthService>(),
                CreateNoOp<IAuditService>()));

        AssertConstructorNullGuard(
            "authService",
            () => new InventoryPageViewModel(
                CreateNoOp<IInventoryService>(),
                CreateNoOp<IProductService>(),
                CreateNoOp<ISettingsService>(),
                null!,
                CreateNoOp<IAuditService>()));

        AssertConstructorNullGuard(
            "auditService",
            () => new InventoryPageViewModel(
                CreateNoOp<IInventoryService>(),
                CreateNoOp<IProductService>(),
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IAuthService>(),
                null!));
    }

    /// <summary>
    /// Verifies <see cref="ReportsPageViewModel"/> metadata and constructor guard behavior.
    /// </summary>
    [Fact]
    public void ReportsPageViewModel_ShouldExposeExpectedMetadataAndGuardNullDependencies()
    {
        var viewModel = new ReportsPageViewModel(
            CreateNoOp<IReportService>(),
            CreateNoOp<ISettingsService>(),
            CreateNoOp<IReportExportService>(),
            CreateNoOp<IInventoryService>(),
            CreateNoOp<IAuthService>(),
            CreateNoOp<ISalesService>());

        Assert.Equal("Reports", viewModel.Title);
        Assert.Equal("Sales and inventory reports.", viewModel.Description);

        AssertConstructorNullGuard(
            "reportService",
            () => new ReportsPageViewModel(
                null!,
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IReportExportService>(),
                CreateNoOp<IInventoryService>(),
                CreateNoOp<IAuthService>(),
                CreateNoOp<ISalesService>()));

        AssertConstructorNullGuard(
            "settingsService",
            () => new ReportsPageViewModel(
                CreateNoOp<IReportService>(),
                null!,
                CreateNoOp<IReportExportService>(),
                CreateNoOp<IInventoryService>(),
                CreateNoOp<IAuthService>(),
                CreateNoOp<ISalesService>()));

        AssertConstructorNullGuard(
            "reportExportService",
            () => new ReportsPageViewModel(
                CreateNoOp<IReportService>(),
                CreateNoOp<ISettingsService>(),
                null!,
                CreateNoOp<IInventoryService>(),
                CreateNoOp<IAuthService>(),
                CreateNoOp<ISalesService>()));

        AssertConstructorNullGuard(
            "inventoryService",
            () => new ReportsPageViewModel(
                CreateNoOp<IReportService>(),
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IReportExportService>(),
                null!,
                CreateNoOp<IAuthService>(),
                CreateNoOp<ISalesService>()));

        AssertConstructorNullGuard(
            "authService",
            () => new ReportsPageViewModel(
                CreateNoOp<IReportService>(),
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IReportExportService>(),
                CreateNoOp<IInventoryService>(),
                null!,
                CreateNoOp<ISalesService>()));

        AssertConstructorNullGuard(
            "salesService",
            () => new ReportsPageViewModel(
                CreateNoOp<IReportService>(),
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IReportExportService>(),
                CreateNoOp<IInventoryService>(),
                CreateNoOp<IAuthService>(),
                null!));
    }

    /// <summary>
    /// Verifies <see cref="SettingsPageViewModel"/> metadata and constructor guard behavior.
    /// </summary>
    [Fact]
    public void SettingsPageViewModel_ShouldExposeExpectedMetadataAndGuardNullDependencies()
    {
        var viewModel = new SettingsPageViewModel(
            CreateNoOp<ISettingsService>(),
            CreateNoOp<IAuthService>(),
            CreateNoOp<IDatabaseBackupService>());

        Assert.Equal("Settings", viewModel.Title);
        Assert.Equal("App and register configuration.", viewModel.Description);

        AssertConstructorNullGuard(
            "settingsService",
            () => new SettingsPageViewModel(
                null!,
                CreateNoOp<IAuthService>(),
                CreateNoOp<IDatabaseBackupService>()));

        AssertConstructorNullGuard(
            "authService",
            () => new SettingsPageViewModel(
                CreateNoOp<ISettingsService>(),
                null!,
                CreateNoOp<IDatabaseBackupService>()));

        AssertConstructorNullGuard(
            "databaseBackupService",
            () => new SettingsPageViewModel(
                CreateNoOp<ISettingsService>(),
                CreateNoOp<IAuthService>(),
                null!));
    }

    private static void AssertConstructorNullGuard(string expectedParamName, Action constructorCall)
    {
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(constructorCall);
        Assert.Equal(expectedParamName, exception.ParamName);
    }

    private static TService CreateNoOp<TService>()
        where TService : class
    {
        return DispatchProxy.Create<TService, NoOpDispatchProxy>();
    }

    private class NoOpDispatchProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod is null)
            {
                return null;
            }

            Type returnType = targetMethod.ReturnType;
            return GetDefaultValue(returnType);
        }

        private static object? GetDefaultValue(Type returnType)
        {
            if (returnType == typeof(void))
            {
                return null;
            }

            if (returnType == typeof(Task))
            {
                return Task.CompletedTask;
            }

            if (returnType == typeof(ValueTask))
            {
                return ValueTask.CompletedTask;
            }

            if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
            {
                Type innerType = returnType.GenericTypeArguments[0];
                object? defaultInner = innerType.IsValueType ? Activator.CreateInstance(innerType) : null;
                MethodInfo fromResult = typeof(Task)
                    .GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .Single(static method => method.Name == nameof(Task.FromResult) && method.IsGenericMethod);

                return fromResult.MakeGenericMethod(innerType).Invoke(null, [defaultInner]);
            }

            if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(ValueTask<>))
            {
                Type innerType = returnType.GenericTypeArguments[0];
                object? defaultInner = innerType.IsValueType ? Activator.CreateInstance(innerType) : null;
                return Activator.CreateInstance(returnType, defaultInner);
            }

            return returnType.IsValueType ? Activator.CreateInstance(returnType) : null;
        }
    }
}
