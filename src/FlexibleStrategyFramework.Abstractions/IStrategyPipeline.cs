namespace FlexibleStrategyFramework.Abstractions;

/// <summary>
/// Executes a pipeline of strategy steps
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public interface IStrategyPipeline<TContext>
    where TContext : IContext
{
    /// <summary>
    /// Executes the strategy pipeline
    /// </summary>
    /// <param name="context">Execution context</param>
    /// <param name="configuration">Pipeline configuration</param>
    /// <returns>Pipeline execution result</returns>
    Task<PipelineResult<TContext>> ExecuteAsync(TContext context,
                                                PipelineConfiguration configuration = null);
}