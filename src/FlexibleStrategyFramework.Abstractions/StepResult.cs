namespace FlexibleStrategyFramework.Abstractions;

/// <summary>
/// Represents the result of a strategy step execution
/// </summary>
public class StepResult
{
    /// <summary>
    /// Whether the step executed successfully
    /// </summary>
    public bool IsSuccess { get; set; }

    /// <summary>
    /// Message describing the result
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// Whether pipeline should continue after this step
    /// </summary>
    public bool ShouldContinue { get; set; } = true;

    /// <summary>
    /// Additional output data from the step
    /// </summary>
    public Dictionary<string, object> OutputData { get; set; } = new();

    /// <summary>
    /// Time taken to execute the step
    /// </summary>
    public TimeSpan ExecutionTime { get; set; }

    /// <summary>
    /// Creates a successful step result
    /// </summary>
    /// <param name="message">Optional success message</param>
    /// <returns>Successful step result</returns>
    public static StepResult Success(string message = null)
        => new()
        {
            IsSuccess = true,
            Message = message
        };

    /// <summary>
    /// Creates a failed step result
    /// </summary>
    /// <param name="message">Failure message</param>
    /// <param name="shouldContinue">Whether pipeline should continue</param>
    /// <returns>Failed step result</returns>
    public static StepResult Failure(string message, bool shouldContinue = false)
        => new()
        {
            IsSuccess = false,
            Message = message,
            ShouldContinue = shouldContinue
        };
}