namespace FlexibleStrategyFramework.Abstractions;

/// <summary>
/// Registry for managing strategy instances
/// </summary>
public interface IStrategyRegistry
{
    /// <summary>
    /// Registers a strategy step
    /// </summary>
    /// <typeparam name="TContext">Type of context</typeparam>
    /// <param name="strategy">Strategy step to register</param>
    void RegisterStrategy<TContext>(IStrategyStep<TContext> strategy)
        where TContext : IContext;

    /// <summary>
    /// Gets all strategy steps for a context type
    /// </summary>
    /// <typeparam name="TContext">Type of context</typeparam>
    /// <returns>Collection of strategy steps</returns>
    IEnumerable<IStrategyStep<TContext>> GetStrategies<TContext>()
        where TContext : IContext;

    /// <summary>
    /// Gets a specific strategy step by name
    /// </summary>
    /// <typeparam name="TContext">Type of context</typeparam>
    /// <param name="stepName">Name of the step</param>
    /// <returns>Strategy step or null</returns>
    IStrategyStep<TContext> GetStrategy<TContext>(string stepName)
        where TContext : IContext;

    /// <summary>
    /// Removes a strategy step by name
    /// </summary>
    /// <typeparam name="TContext">Type of context</typeparam>
    /// <param name="stepName">Name of the step to remove</param>
    void RemoveStrategy<TContext>(string stepName)
        where TContext : IContext;
}