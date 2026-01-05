using FlexibleStrategyFramework.Abstractions;
using System.Collections.Concurrent;

namespace FlexibleStrategyFramework.Core;

/// <summary>
/// Registry for managing strategy instances
/// </summary>
public class StrategyRegistry : IStrategyRegistry
{
    private readonly ConcurrentDictionary<Type, List<object>> _strategies = new();
    private readonly ConcurrentDictionary<string, Type> _contextTypeCache = new();

    /// <inheritdoc/>
    public void RegisterStrategy<TContext>(IStrategyStep<TContext> strategy)
        where TContext : IContext
    {
        var contextType = typeof(TContext);
        var strategies = _strategies.GetOrAdd(contextType, _ => new List<object>());

        // Remove strategy with duplicate name
        strategies.RemoveAll(s =>
            ((IStrategyStep<TContext>)s).StepName == strategy.StepName);

        strategies.Add(strategy);

        // Cache context type for faster lookup
        _contextTypeCache[strategy.StepName] = contextType;
    }

    /// <inheritdoc/>
    public IEnumerable<IStrategyStep<TContext>> GetStrategies<TContext>()
        where TContext : IContext
    {
        if (_strategies.TryGetValue(typeof(TContext), out var strategies))
        {
            return strategies.Cast<IStrategyStep<TContext>>();
        }

        return Enumerable.Empty<IStrategyStep<TContext>>();
    }

    /// <inheritdoc/>
    public IStrategyStep<TContext> GetStrategy<TContext>(string stepName)
        where TContext : IContext
    {
        return GetStrategies<TContext>()
            .FirstOrDefault(s => s.StepName == stepName);
    }

    /// <inheritdoc/>
    public void RemoveStrategy<TContext>(string stepName)
        where TContext : IContext
    {
        if (_strategies.TryGetValue(typeof(TContext), out var strategies))
        {
            strategies.RemoveAll(s =>
                ((IStrategyStep<TContext>)s).StepName == stepName);
        }

        _contextTypeCache.TryRemove(stepName, out _);
    }

    /// <summary>
    /// Gets all registered strategy types
    /// </summary>
    /// <returns>Dictionary of context types to strategy lists</returns>
    public IReadOnlyDictionary<Type, List<object>> GetAllStrategies()
        => _strategies;
}