using FlexibleStrategyFramework.Abstractions;

namespace FlexibleStrategyFramework.Core;

/// <summary>
/// Builder for creating strategy selectors
/// </summary>
public static class StrategySelectorBuilder
{
    /// <summary>
    /// Creates a new strategy selector
    /// </summary>
    public static StrategySelector<TContext> Create<TContext>(string stepName)
        where TContext : IContext
    {
        return new StrategySelector<TContext>(stepName);
    }
}