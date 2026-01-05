using FlexibleStrategyFramework.Abstractions;
using FlexibleStrategyFramework.Core;
using FlexibleStrategyFramework.Extensions.Monitoring;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FlexibleStrategyFramework;

/// <summary>
/// Extension methods for registering Flexible Strategy Framework services
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds Flexible Strategy Framework to the service collection
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="configure">Configuration action</param>
    /// <returns>Service collection</returns>
    public static IServiceCollection AddFlexibleStrategyFramework(this IServiceCollection services,
                                                                  Action<StrategyFrameworkOptions> configure = null)
    {
        var options = new StrategyFrameworkOptions();
        configure?.Invoke(options);

        // Register core services
        services.TryAddSingleton<IStrategyRegistry, StrategyRegistry>();
        services.TryAddScoped(typeof(IStrategyPipeline<>), typeof(StrategyPipeline<>));
        services.TryAddTransient(typeof(StrategyBuilder<>));

        // Register options
        services.AddSingleton(options);

        // Register monitoring if enabled
        if (options.EnableMetrics)
        {
            services.TryAddSingleton<IStrategyMetricsCollector, DefaultStrategyMetricsCollector>();
        }

        return services;
    }

    /// <summary>
    /// Adds a strategy step to the service collection
    /// </summary>
    /// <typeparam name="TStrategy">Strategy type</typeparam>
    /// <typeparam name="TContext">Context type</typeparam>
    /// <param name="services">Service collection</param>
    /// <param name="lifetime">Service lifetime</param>
    /// <returns>Service collection</returns>
    public static IServiceCollection AddStrategy<TStrategy, TContext>(this IServiceCollection services,
                                                                      ServiceLifetime lifetime = ServiceLifetime.Transient)
        where TStrategy : class, IStrategyStep<TContext>
        where TContext : IContext
    {
        switch (lifetime)
        {
            case ServiceLifetime.Singleton:
                services.AddSingleton<IStrategyStep<TContext>, TStrategy>();
                break;
            case ServiceLifetime.Scoped:
                services.AddScoped<IStrategyStep<TContext>, TStrategy>();
                break;
            case ServiceLifetime.Transient:
            default:
                services.AddTransient<IStrategyStep<TContext>, TStrategy>();
                break;
        }

        return services;
    }

    /// <summary>
    /// Adds all strategy steps from an assembly
    /// </summary>
    /// <param name="services">Service collection</param>
    /// <param name="assemblyMarkerType">Type from the assembly to scan</param>
    /// <param name="lifetime">Service lifetime</param>
    /// <returns>Service collection</returns>
    public static IServiceCollection AddStrategiesFromAssembly(this IServiceCollection services,
                                                               Type assemblyMarkerType,
                                                               ServiceLifetime lifetime = ServiceLifetime.Transient)
    {
        var assembly = assemblyMarkerType.Assembly;
        var strategyTypes = assembly.GetTypes()
            .Where(t => !t.IsAbstract && !t.IsInterface)
            .Where(t => t.GetInterfaces()
                .Any(i => i.IsGenericType &&
                         i.GetGenericTypeDefinition() == typeof(IStrategyStep<>)));

        foreach (var type in strategyTypes)
        {
            var interfaceType = type.GetInterfaces()
                .First(i => i.IsGenericType &&
                           i.GetGenericTypeDefinition() == typeof(IStrategyStep<>));

            var addMethod = typeof(ServiceCollectionExtensions)
                .GetMethod(nameof(AddStrategy), new[] { typeof(IServiceCollection), typeof(ServiceLifetime) });

            var genericMethod = addMethod.MakeGenericMethod(type, interfaceType.GetGenericArguments()[0]);
            genericMethod.Invoke(null, new object[] { services, lifetime });
        }

        return services;
    }
}

/// <summary>
/// Options for Flexible Strategy Framework
/// </summary>
public class StrategyFrameworkOptions
{
    /// <summary>
    /// Whether to enable logging (default: true)
    /// </summary>
    public bool EnableLogging { get; set; } = true;

    /// <summary>
    /// Whether to enable metrics collection (default: false)
    /// </summary>
    public bool EnableMetrics { get; set; } = false;

    /// <summary>
    /// Whether to auto-discover strategies (default: false)
    /// </summary>
    public bool AutoDiscoverStrategies { get; set; } = false;

    /// <summary>
    /// Default pipeline name (default: "Default")
    /// </summary>
    public string DefaultPipelineName { get; set; } = "Default";

    /// <summary>
    /// Default timeout for pipeline execution (default: 30 seconds)
    /// </summary>
    public TimeSpan DefaultTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Whether to enable circuit breaker pattern (default: false)
    /// </summary>
    public bool EnableCircuitBreaker { get; set; } = false;

    /// <summary>
    /// Circuit breaker failure threshold (default: 5)
    /// </summary>
    public int CircuitBreakerFailureThreshold { get; set; } = 5;

    /// <summary>
    /// Circuit breaker reset timeout (default: 30 seconds)
    /// </summary>
    public TimeSpan CircuitBreakerResetTimeout { get; set; } = TimeSpan.FromSeconds(30);
}