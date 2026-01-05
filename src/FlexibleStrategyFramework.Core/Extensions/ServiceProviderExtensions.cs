namespace FlexibleStrategyFramework.Core.Extensions;

/// <summary>
/// Extension methods for IServiceProvider
/// </summary>
public static class ServiceProviderExtensions
{
    /// <summary>
    /// Gets a required service from the service provider
    /// </summary>
    /// <typeparam name="T">Service type</typeparam>
    /// <param name="serviceProvider">Service provider</param>
    /// <returns>Service instance</returns>
    public static T GetRequiredService<T>(this IServiceProvider serviceProvider)
        where T : class
    {
        if (serviceProvider == null)
            throw new ArgumentNullException(nameof(serviceProvider));

        var service = serviceProvider.GetService(typeof(T)) as T;
        if (service == null)
            throw new InvalidOperationException($"Service of type {typeof(T).Name} is not registered.");

        return service;
    }
}