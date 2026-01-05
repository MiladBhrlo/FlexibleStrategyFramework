namespace FlexibleStrategyFramework.Core;

/// <summary>
/// Simple context implementation for basic scenarios
/// </summary>
public class SimpleContext : BaseContext
{
    /// <summary>
    /// Type of operation
    /// </summary>
    public string OperationType { get; set; }

    /// <summary>
    /// Operation parameters
    /// </summary>
    public Dictionary<string, object> Parameters { get; set; } = new();
}