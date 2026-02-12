// -----------------------------------------------------------------------------
// File: DependencyInjection/ApplicationServiceCollectionExtensions.cs
// Purpose: Registers application-layer use cases/services into DI.
// Scope: Step 4 DI registration skeleton.
// -----------------------------------------------------------------------------

using Microsoft.Extensions.DependencyInjection;
using POS.Application.UseCases;

namespace POS.Application.DependencyInjection;

/// <summary>
/// Dependency-injection extension methods for application-layer components.
/// </summary>
public static class ApplicationServiceCollectionExtensions
{
    /// <summary>
    /// Adds application-layer components to the provided service collection.
    /// </summary>
    /// <param name="services">DI service collection.</param>
    /// <returns>The same service collection for fluent configuration.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is <see langword="null"/>.</exception>
    public static IServiceCollection AddPosApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // These use-case registrations are safe before infrastructure implementations exist.
        services.AddTransient<CalculateCartTotalsUseCase>();
        services.AddTransient<ValidateRefundPolicyUseCase>();

        return services;
    }
}