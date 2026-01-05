using FlexibleStrategyFramework.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace FlexibleStrategyFramework.Core;

/// <summary>
/// Builder for creating and executing strategy sequences
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public class StrategyBuilder<TContext> where TContext : IContext
{
    private readonly List<IStrategyStep<TContext>> _steps = new();
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Initializes a new instance of StrategyBuilder
    /// </summary>
    public StrategyBuilder(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Adds a strategy step by type
    /// </summary>
    /// <typeparam name="TStep">Strategy step type</typeparam>
    /// <returns>This builder</returns>
    public StrategyBuilder<TContext> AddStep<TStep>()
        where TStep : IStrategyStep<TContext>
    {
        var step = _serviceProvider.GetRequiredService<TStep>();
        _steps.Add(step);
        return this;
    }

    /// <summary>
    /// Adds a strategy step instance
    /// </summary>
    /// <param name="step">Strategy step</param>
    /// <returns>This builder</returns>
    public StrategyBuilder<TContext> AddStep(IStrategyStep<TContext> step)
    {
        _steps.Add(step);
        return this;
    }

    /// <summary>
    /// Adds a delegate-based strategy step
    /// </summary>
    /// <param name="stepName">Step name</param>
    /// <param name="executeFunc">Execution function</param>
    /// <returns>This builder</returns>
    public StrategyBuilder<TContext> AddStep(string stepName,
                                             Func<TContext, Task<StepResult>> executeFunc,
                                             int priority = 100)
    {
        var step = new DelegateStrategyStep<TContext>(stepName, executeFunc)
        {
            Priority = priority
        };
        _steps.Add(step);
        return this;
    }

    /// <summary>
    /// Executes the configured strategy sequence
    /// </summary>
    /// <param name="context">Execution context</param>
    /// <returns>Execution result</returns>
    public async Task<SimpleResult> ExecuteAsync(TContext context)
    {
        var result = new SimpleResult();

        foreach (var step in _steps.OrderBy(s => s.Priority))
        {
            try
            {
                var stepResult = await step.ExecuteAsync(context);

                if (!stepResult.IsSuccess)
                {
                    result.Errors.Add($"{step.StepName}: {stepResult.Message}");
                    result.IsSuccess = false;
                    result.Data[$"Step.{step.StepName}.Result"] = stepResult;
                    break;
                }

                result.Data[$"Step.{step.StepName}.Result"] = stepResult;
            }
            catch (Exception ex)
            {
                result.Errors.Add($"{step.StepName}: {ex.Message}");
                result.IsSuccess = false;
                result.Data[$"Step.{step.StepName}.Error"] = ex;
                break;
            }
        }

        return result;
    }
}

/// <summary>
/// Delegate-based strategy step implementation
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public class DelegateStrategyStep<TContext> : IStrategyStep<TContext>
    where TContext : IContext
{
    private readonly Func<TContext, Task<StepResult>> _executeFunc;

    /// <inheritdoc/>
    public string StrategyName => $"Delegate:{StepName}";

    /// <inheritdoc/>
    public string StepName { get; }

    /// <inheritdoc/>
    public int Priority { get; set; } = 100;

    /// <summary>
    /// Initializes a new instance of DelegateStrategyStep
    /// </summary>
    public DelegateStrategyStep(string stepName,
                                Func<TContext, Task<StepResult>> executeFunc)
    {
        StepName = stepName;
        _executeFunc = executeFunc;
    }

    /// <inheritdoc/>
    public Task<StepResult> ExecuteAsync(TContext context)
        => _executeFunc(context);
}

/// <summary>
/// Simple execution result
/// </summary>
public class SimpleResult
{
    /// <summary>
    /// Whether execution was successful
    /// </summary>
    public bool IsSuccess { get; set; } = true;

    /// <summary>
    /// List of errors encountered
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// Additional execution data
    /// </summary>
    public Dictionary<string, object> Data { get; set; } = new();
}