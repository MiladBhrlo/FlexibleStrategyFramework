namespace FlexibleStrategyFramework.Abstractions;

/// <summary>
/// Represents a single step in a strategy pipeline
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public interface IStrategyStep<TContext> : IStrategy
    where TContext : IContext
{
    /// <summary>
    /// Unique name of the step
    /// </summary>
    string StepName { get; }

    /// <summary>
    /// Executes the strategy step
    /// </summary>
    /// <param name="context">Execution context</param>
    /// <returns>Step execution result</returns>
    Task<StepResult> ExecuteAsync(TContext context);
}
