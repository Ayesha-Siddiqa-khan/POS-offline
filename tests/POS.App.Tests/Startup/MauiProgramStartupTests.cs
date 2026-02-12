// -----------------------------------------------------------------------------
// File: Startup/MauiProgramStartupTests.cs
// Purpose: Verifies MAUI startup registration and database initialization wiring.
// Scope: Step 51 app bootstrap contract coverage.
// -----------------------------------------------------------------------------

using System.Reflection;
using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using POS.Infrastructure.Data;
using Xunit;

namespace POS.App.Tests.Startup;

/// <summary>
/// Tests for <see cref="MauiProgram"/> startup registration and initialization behavior.
/// </summary>
public sealed class MauiProgramStartupTests
{
    /// <summary>
    /// Verifies private startup registration hook exists with expected signature.
    /// </summary>
    [Fact]
    public void RegisterServices_MethodShouldExistWithExpectedSignature()
    {
        MethodInfo? method = typeof(MauiProgram).GetMethod(
            "RegisterServices",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.NotNull(method);
        Assert.True(method!.IsPrivate);
        Assert.True(method.IsStatic);

        ParameterInfo parameter = Assert.Single(method.GetParameters());
        Assert.Equal(typeof(IServiceCollection), parameter.ParameterType);
    }

    /// <summary>
    /// Verifies null service provider input is rejected by startup initialization.
    /// </summary>
    [Fact]
    public void InitializeDatabase_WithNullServices_ShouldThrowArgumentNullException()
    {
        ArgumentNullException exception = Assert.Throws<ArgumentNullException>(
            () => InvokeInitializeDatabase(services: null!));

        Assert.Equal("services", exception.ParamName);
    }

    /// <summary>
    /// Verifies startup initialization resolves and runs the database initializer once.
    /// </summary>
    [Fact]
    public void InitializeDatabase_WithInitializerRegistered_ShouldInvokeInitializerOnce()
    {
        var fakeInitializer = new FakeDatabaseInitializer(static () => Task.CompletedTask);
        using ServiceProvider serviceProvider = new ServiceCollection()
            .AddScoped<IDatabaseInitializer>(_ => fakeInitializer)
            .BuildServiceProvider();

        InvokeInitializeDatabase(serviceProvider);

        Assert.Equal(1, fakeInitializer.InitializeCallCount);
    }

    /// <summary>
    /// Verifies startup initialization wraps initializer failures with a descriptive startup exception.
    /// </summary>
    [Fact]
    public void InitializeDatabase_WhenInitializerThrows_ShouldWrapFailure()
    {
        var fakeInitializer = new FakeDatabaseInitializer(
            static () => throw new InvalidOperationException("boom"));

        using ServiceProvider serviceProvider = new ServiceCollection()
            .AddScoped<IDatabaseInitializer>(_ => fakeInitializer)
            .BuildServiceProvider();

        InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
            () => InvokeInitializeDatabase(serviceProvider));

        Assert.Equal("Local SQLite initialization failed during app startup.", exception.Message);
        Assert.NotNull(exception.InnerException);
        Assert.Equal("boom", exception.InnerException!.Message);
        Assert.Equal(1, fakeInitializer.InitializeCallCount);
    }

    private static void InvokeInitializeDatabase(IServiceProvider services)
    {
        MethodInfo method = typeof(MauiProgram).GetMethod(
            "InitializeDatabase",
            BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("Could not find MauiProgram.InitializeDatabase.");

        InvokeMethodWithoutTargetInvocationWrapping(method, services);
    }

    private static void InvokeMethodWithoutTargetInvocationWrapping(MethodInfo method, params object?[]? arguments)
    {
        try
        {
            method.Invoke(obj: null, arguments);
        }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            // Preserve original stack to keep failures actionable.
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }

    private sealed class FakeDatabaseInitializer : IDatabaseInitializer
    {
        private readonly Func<Task> _initializeHandler;

        public FakeDatabaseInitializer(Func<Task> initializeHandler)
        {
            _initializeHandler = initializeHandler ?? throw new ArgumentNullException(nameof(initializeHandler));
        }

        public int InitializeCallCount { get; private set; }

        public Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            InitializeCallCount++;
            cancellationToken.ThrowIfCancellationRequested();
            return _initializeHandler();
        }
    }
}
