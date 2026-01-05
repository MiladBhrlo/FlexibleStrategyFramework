namespace FlexibleStrategyFramework.Abstractions;

/// <summary>
/// Represents a conditional strategy that can determine if it should be executed
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public interface IConditionalStrategy<TContext> : IStrategyStep<TContext>
    where TContext : IContext
{
    /// <summary>
    /// Determines if the strategy is applicable to the given context
    /// </summary>
    /// <param name="context">Execution context</param>
    /// <returns>True if the strategy should be executed</returns>
    Task<bool> IsApplicableAsync(TContext context);
}