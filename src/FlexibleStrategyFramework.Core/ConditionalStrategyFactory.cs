using FlexibleStrategyFramework.Abstractions;

namespace FlexibleStrategyFramework.Core;

/// <summary>
/// Factory for creating conditional strategies
/// </summary>
public static class ConditionalStrategyFactory
{
    /// <summary>
    /// Creates a conditional strategy step
    /// </summary>
    public static IStrategyStep<TContext> CreateConditional<TContext>(string stepName,
                                                                      Func<TContext, Task<bool>> condition,
                                                                      Func<TContext, Task<StepResult>> executeFunc,
                                                                      int priority = 100)
        where TContext : IContext
    {
        return new ConditionalDelegateStrategyStep<TContext>(stepName,
                                                             condition,
                                                             executeFunc,
                                                             priority);
    }

    /// <summary>
    /// Creates a conditional strategy with simple condition
    /// </summary>
    public static IStrategyStep<TContext> CreateConditional<TContext>(string stepName,
                                                                      Func<TContext, bool> condition,
                                                                      Func<TContext, Task<StepResult>> executeFunc,
                                                                      int priority = 100)
        where TContext : IContext
    {
        return CreateConditional<TContext>(stepName,
                                           async ctx => await Task.FromResult(condition(ctx)),
                                           executeFunc,
                                           priority);
    }

    /// <summary>
    /// Creates a strategy that executes based on a property value
    /// </summary>
    public static IStrategyStep<TContext> CreatePropertyBased<TContext, TValue>(string stepName,
                                                                                Func<TContext, TValue> propertySelector,
                                                                                Dictionary<TValue, Func<TContext, Task<StepResult>>> valueHandlers,
                                                                                Func<TContext, Task<StepResult>> defaultHandler = null,
                                                                                int priority = 100)
        where TContext : IContext
    {
        return new StrategySelector<TContext>(stepName)
        {
            Priority = priority
        }
        .AddConditionalStrategiesFromDictionary(propertySelector, valueHandlers, defaultHandler);
    }
}

/// <summary>
/// Delegate-based conditional strategy step
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public class ConditionalDelegateStrategyStep<TContext> : IStrategyStep<TContext>, IConditionalStrategy<TContext>
    where TContext : IContext
{
    private readonly Func<TContext, Task<bool>> _condition;
    private readonly Func<TContext, Task<StepResult>> _executeFunc;

    /// <inheritdoc/>
    public string StrategyName => $"ConditionalDelegate:{StepName}";

    /// <inheritdoc/>
    public string StepName { get; }

    /// <inheritdoc/>
    public int Priority { get; set; }

    /// <summary>
    /// Initializes a new instance
    /// </summary>
    public ConditionalDelegateStrategyStep(string stepName,
                                           Func<TContext, Task<bool>> condition,
                                           Func<TContext, Task<StepResult>> executeFunc,
                                           int priority = 100)
    {
        StepName = stepName;
        _condition = condition;
        _executeFunc = executeFunc;
        Priority = priority;
    }

    /// <inheritdoc/>
    public Task<bool> IsApplicableAsync(TContext context)
    {
        return _condition(context);
    }

    /// <inheritdoc/>
    public Task<StepResult> ExecuteAsync(TContext context)
    {
        return _executeFunc(context);
    }
}

/// <summary>
/// Extension methods for StrategySelector
/// </summary>
public static class StrategySelectorExtensions
{
    /// <summary>
    /// Adds conditional strategies from a dictionary of value handlers
    /// </summary>
    public static StrategySelector<TContext> AddConditionalStrategiesFromDictionary<TContext, TValue>(this StrategySelector<TContext> selector,
                                                                                                      Func<TContext, TValue> propertySelector,
                                                                                                      Dictionary<TValue, Func<TContext, Task<StepResult>>> valueHandlers,
                                                                                                      Func<TContext, Task<StepResult>> defaultHandler = null)
        where TContext : IContext
    {
        foreach (var kvp in valueHandlers)
        {
            var value = kvp.Key;
            var handler = kvp.Value;

            selector.AddConditionalStrategy(ctx => Task.FromResult(propertySelector(ctx)?.Equals(value) == true),
                                            new DelegateStrategyStep<TContext>($"{selector.StepName}_{value}", handler));
        }

        if (defaultHandler != null)
        {
            selector.DefaultStrategy = new DelegateStrategyStep<TContext>($"{selector.StepName}_Default",
                                                                          defaultHandler);
        }

        return selector;
    }

    /// <summary>
    /// Adds a range-based condition
    /// </summary>
    public static StrategySelector<TContext> AddRangeCondition<TContext, TValue>(this StrategySelector<TContext> selector,
                                                                                 Func<TContext, TValue> propertySelector,
                                                                                 TValue min,
                                                                                 TValue max,
                                                                                 IStrategyStep<TContext> strategy,
                                                                                 IComparer<TValue> comparer = null)
        where TContext : IContext
        where TValue : IComparable<TValue>
    {
        comparer ??= Comparer<TValue>.Default;

        selector.AddConditionalStrategy(ctx =>
            {
                var value = propertySelector(ctx);
                return Task.FromResult(comparer.Compare(value, min) >= 0 && comparer.Compare(value, max) < 0);
            },
            strategy);

        return selector;
    }
}