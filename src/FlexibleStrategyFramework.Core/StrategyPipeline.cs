using FlexibleStrategyFramework.Abstractions;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace FlexibleStrategyFramework.Core;

/// <summary>
/// Default implementation of strategy pipeline
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public class StrategyPipeline<TContext> : IStrategyPipeline<TContext>
    where TContext : IContext
{
    private readonly IStrategyRegistry _registry;
    private readonly ILogger<StrategyPipeline<TContext>> _logger;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Initializes a new instance of StrategyPipeline
    /// </summary>
    public StrategyPipeline(IStrategyRegistry registry,
                            ILogger<StrategyPipeline<TContext>> logger,
                            IServiceProvider serviceProvider)
    {
        _registry = registry;
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    /// <inheritdoc/>
    public async Task<PipelineResult<TContext>> ExecuteAsync(TContext context,
                                                             PipelineConfiguration configuration = null)
    {
        configuration ??= PipelineConfiguration.Default;

        var result = new PipelineResult<TContext>
        {
            ContextId = context.ContextId,
            StartedAt = DateTime.UtcNow
        };

        _logger.LogInformation("Starting pipeline execution for context: {ContextId}", context.ContextId);

        using var timeoutCts = configuration.Timeout.HasValue
            ? new CancellationTokenSource(configuration.Timeout.Value)
            : new CancellationTokenSource();

        try
        {
            // Get applicable strategies
            var strategies = await GetApplicableStrategiesAsync(context, configuration, timeoutCts.Token);

            if (!strategies.Any())
            {
                _logger.LogWarning("No applicable strategies found for context {ContextId}", context.ContextId);
                result.AddWarning("No applicable strategies found");
                return result;
            }

            // Execute strategies
            if (configuration.EnableParallelExecution)
                await ExecuteParallelAsync(strategies, context, result, configuration, timeoutCts.Token);
            else
                await ExecuteSequentialAsync(strategies, context, result, configuration, timeoutCts.Token);

            result.CompletedAt = DateTime.UtcNow;
            result.Duration = result.CompletedAt - result.StartedAt;

            _logger.LogInformation(
                "Pipeline execution completed for context: {ContextId}. Success: {IsSuccess}, Duration: {Duration}",
                context.ContextId, result.IsSuccess, result.Duration);
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested)
        {
            result.AddError($"Pipeline execution timed out after {configuration.Timeout}");
            _logger.LogWarning("Pipeline execution timed out for context: {ContextId}", context.ContextId);
        }
        catch (Exception ex)
        {
            result.AddError($"Pipeline execution failed: {ex.Message}");
            _logger.LogError(ex, "Pipeline execution failed for context: {ContextId}", context.ContextId);
        }

        return result;
    }

    private async Task<List<IStrategyStep<TContext>>> GetApplicableStrategiesAsync(TContext context,
                                                                                   PipelineConfiguration configuration,
                                                                                   CancellationToken cancellationToken)
    {
        var allStrategies = _registry.GetStrategies<TContext>();

        // Filter based on RequiredSteps if specified
        if (configuration.RequiredSteps?.Any() == true)
        {
            return allStrategies
                .Where(s => configuration.RequiredSteps.Contains(s.StepName))
                .OrderBy(s => s.Priority)
                .ToList();
        }

        // Get all applicable strategies
        var applicableStrategies = new List<IStrategyStep<TContext>>();

        foreach (var strategy in allStrategies)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Check if strategy implements IConditionalStrategy
            if (strategy is IConditionalStrategy<TContext> conditional)
            {
                if (await conditional.IsApplicableAsync(context))
                    applicableStrategies.Add(strategy);
            }
            else
            {
                applicableStrategies.Add(strategy);
            }
        }

        return applicableStrategies
            .OrderBy(s => s.Priority)
            .ToList();
    }

    private async Task ExecuteSequentialAsync(List<IStrategyStep<TContext>> strategies,
                                              TContext context,
                                              PipelineResult<TContext> result,
                                              PipelineConfiguration configuration,
                                              CancellationToken cancellationToken)
    {
        foreach (var strategy in strategies)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var stepResult = await ExecuteStrategyWithMetricsAsync(strategy, context, cancellationToken);
            result.AddStepResult(strategy.StepName, stepResult);

            if (!stepResult.IsSuccess && configuration.StopOnFirstFailure)
            {
                result.AddError($"Pipeline stopped at step '{strategy.StepName}': {stepResult.Message}");
                break;
            }
        }
    }

    private async Task ExecuteParallelAsync(List<IStrategyStep<TContext>> strategies,
                                            TContext context,
                                            PipelineResult<TContext> result,
                                            PipelineConfiguration configuration,
                                            CancellationToken cancellationToken)
    {
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = configuration.MaxDegreeOfParallelism,
            CancellationToken = cancellationToken
        };

        var stepResults = new Dictionary<string, StepResult>();
        var lockObject = new object();

        await Parallel.ForEachAsync(strategies, options, async (strategy, ct) =>
        {
            var stepResult = await ExecuteStrategyWithMetricsAsync(strategy, context, ct);

            lock (lockObject)
            {
                stepResults[strategy.StepName] = stepResult;
            }
        });

        // Add results in original order
        foreach (var strategy in strategies)
        {
            if (stepResults.TryGetValue(strategy.StepName, out var stepResult))
            {
                result.AddStepResult(strategy.StepName, stepResult);

                if (!stepResult.IsSuccess && configuration.StopOnFirstFailure)
                {
                    result.AddError($"Step '{strategy.StepName}' failed: {stepResult.Message}");
                }
            }
        }
    }

    private async Task<StepResult> ExecuteStrategyWithMetricsAsync(IStrategyStep<TContext> strategy,
                                                                   TContext context,
                                                                   CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            _logger.LogDebug(
                "Executing strategy '{StrategyName}' (Step: {StepName}) for context {ContextId}",
                strategy.StrategyName, strategy.StepName, context.ContextId);

            var result = await strategy.ExecuteAsync(context);
            stopwatch.Stop();

            result.ExecutionTime = stopwatch.Elapsed;

            // Store strategy output in context for use by subsequent strategies
            if (result.OutputData != null)
            {
                foreach (var kvp in result.OutputData)
                {
                    context.SetData($"Step.{strategy.StepName}.{kvp.Key}", kvp.Value);
                }
            }

            _logger.LogDebug(
                "Strategy '{StrategyName}' completed in {ExecutionTime}ms. Success: {IsSuccess}",
                strategy.StrategyName, result.ExecutionTime.TotalMilliseconds, result.IsSuccess);

            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(ex,
                "Error executing strategy '{StrategyName}' for context {ContextId}",
                strategy.StrategyName, context.ContextId);

            return StepResult.Failure(
                $"Error in strategy '{strategy.StrategyName}': {ex.Message}");
        }
    }
}