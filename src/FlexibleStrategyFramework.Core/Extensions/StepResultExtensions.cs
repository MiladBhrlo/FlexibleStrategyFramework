using FlexibleStrategyFramework.Abstractions;

namespace FlexibleStrategyFramework.Core.Extensions;

/// <summary>
/// Extension methods for StepResult
/// </summary>
public static class StepResultExtensions
{
    /// <summary>
    /// Adds output data to a StepResult
    /// </summary>
    public static StepResult WithOutputData(this StepResult stepResult, string key, object value)
    {
        stepResult.OutputData ??= new Dictionary<string, object>();
        stepResult.OutputData[key] = value;
        return stepResult;
    }

    /// <summary>
    /// Adds multiple output data entries to a StepResult
    /// </summary>
    public static StepResult WithOutputData(this StepResult stepResult, Dictionary<string, object> data)
    {
        stepResult.OutputData ??= new Dictionary<string, object>();

        foreach (var kvp in data)
        {
            stepResult.OutputData[kvp.Key] = kvp.Value;
        }

        return stepResult;
    }

    /// <summary>
    /// Sets the execution time for a StepResult
    /// </summary>
    public static StepResult WithExecutionTime(this StepResult stepResult, TimeSpan executionTime)
    {
        stepResult.ExecutionTime = executionTime;
        return stepResult;
    }

    /// <summary>
    /// Sets whether the pipeline should continue
    /// </summary>
    public static StepResult WithContinueFlag(this StepResult stepResult, bool shouldContinue)
    {
        stepResult.ShouldContinue = shouldContinue;
        return stepResult;
    }
}