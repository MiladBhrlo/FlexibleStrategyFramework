namespace FlexibleStrategyFramework.Abstractions;

/// <summary>
/// Configuration for strategy pipeline execution
/// </summary>
public class PipelineConfiguration
{
    /// <summary>
    /// Steps that must be executed
    /// </summary>
    public List<string> RequiredSteps { get; set; } = new();

    /// <summary>
    /// Steps that can be optionally executed
    /// </summary>
    public List<string> OptionalSteps { get; set; } = new();

    /// <summary>
    /// Parameters for individual steps
    /// </summary>
    public Dictionary<string, object> StepParameters { get; set; } = new();

    /// <summary>
    /// Whether to stop on first failure
    /// </summary>
    public bool StopOnFirstFailure { get; set; } = true;

    /// <summary>
    /// Whether to enable parallel execution of steps
    /// </summary>
    public bool EnableParallelExecution { get; set; } = false;

    /// <summary>
    /// Timeout for pipeline execution
    /// </summary>
    public TimeSpan? Timeout { get; set; }

    /// <summary>
    /// Maximum degree of parallelism for parallel execution
    /// </summary>
    public int MaxDegreeOfParallelism { get; set; } = Environment.ProcessorCount;

    /// <summary>
    /// Default configuration
    /// </summary>
    public static PipelineConfiguration Default => new();

    /// <summary>
    /// Minimal configuration (stops on first failure)
    /// </summary>
    public static PipelineConfiguration Minimal => new() { StopOnFirstFailure = true };

    /// <summary>
    /// Full configuration (continues on failure)
    /// </summary>
    public static PipelineConfiguration Full => new() { StopOnFirstFailure = false };
}