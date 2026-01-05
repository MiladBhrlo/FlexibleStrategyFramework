namespace FlexibleStrategyFramework.Abstractions;

/// <summary>
/// Result of pipeline execution
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public class PipelineResult<TContext> where TContext : IContext
{
    /// <summary>
    /// Context ID
    /// </summary>
    public string ContextId { get; set; }

    /// <summary>
    /// When pipeline execution started
    /// </summary>
    public DateTime StartedAt { get; set; }

    /// <summary>
    /// When pipeline execution completed
    /// </summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// Total execution duration
    /// </summary>
    public TimeSpan? Duration { get; set; }

    /// <summary>
    /// Whether pipeline executed successfully
    /// </summary>
    public bool IsSuccess => Errors.Count == 0;

    /// <summary>
    /// List of errors encountered
    /// </summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>
    /// List of warnings encountered
    /// </summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>
    /// Results of individual steps
    /// </summary>
    public Dictionary<string, StepResult> StepResults { get; set; } = new();

    /// <summary>
    /// Adds an error to the result
    /// </summary>
    /// <param name="error">Error message</param>
    public void AddError(string error) => Errors.Add(error);

    /// <summary>
    /// Adds a warning to the result
    /// </summary>
    /// <param name="warning">Warning message</param>
    public void AddWarning(string warning) => Warnings.Add(warning);

    /// <summary>
    /// Adds a step result
    /// </summary>
    /// <param name="stepName">Step name</param>
    /// <param name="result">Step result</param>
    public void AddStepResult(string stepName, StepResult result)
        => StepResults[stepName] = result;
}