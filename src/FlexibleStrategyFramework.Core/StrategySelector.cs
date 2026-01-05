using FlexibleStrategyFramework.Abstractions;

namespace FlexibleStrategyFramework.Core;

/// <summary>
/// Selects the appropriate strategy based on context conditions
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public class StrategySelector<TContext> : IStrategyStep<TContext>
    where TContext : IContext
{
    private readonly Dictionary<Func<TContext, Task<bool>>, IStrategyStep<TContext>> _strategyMap;

    /// <inheritdoc/>
    public string StrategyName => $"StrategySelector:{StepName}";

    /// <inheritdoc/>
    public string StepName { get; }

    /// <inheritdoc/>
    public int Priority { get; set; } = 100;

    /// <summary>
    /// Default strategy if no conditions match
    /// </summary>
    public IStrategyStep<TContext> DefaultStrategy { get; set; }

    /// <summary>
    /// Initializes a new instance of StrategySelector
    /// </summary>
    public StrategySelector(string stepName)
    {
        StepName = stepName;
        _strategyMap = new Dictionary<Func<TContext, Task<bool>>, IStrategyStep<TContext>>();
    }

    /// <summary>
    /// Adds a conditional strategy
    /// </summary>
    /// <param name="condition">Condition to evaluate</param>
    /// <param name="strategy">Strategy to execute if condition is true</param>
    /// <returns>This selector</returns>
    public StrategySelector<TContext> AddConditionalStrategy(Func<TContext, Task<bool>> condition,
                                                             IStrategyStep<TContext> strategy)
    {
        _strategyMap[condition] = strategy;
        return this;
    }

    /// <summary>
    /// Adds a conditional strategy with a simple condition
    /// </summary>
    public StrategySelector<TContext> AddConditionalStrategy(Func<TContext, bool> condition,
                                                             IStrategyStep<TContext> strategy)
    {
        _strategyMap[async ctx => await Task.FromResult(condition(ctx))] = strategy;
        return this;
    }

    /// <inheritdoc/>
    public async Task<StepResult> ExecuteAsync(TContext context)
    {
        // Evaluate conditions in order (they should be mutually exclusive in design)
        foreach (var kvp in _strategyMap)
        {
            var condition = kvp.Key;
            var strategy = kvp.Value;

            if (await condition(context))
            {
                return await strategy.ExecuteAsync(context);
            }
        }

        // Execute default strategy if no conditions match
        if (DefaultStrategy != null)
        {
            return await DefaultStrategy.ExecuteAsync(context);
        }

        return StepResult.Failure($"No strategy matched for selector '{StepName}'");
    }
}