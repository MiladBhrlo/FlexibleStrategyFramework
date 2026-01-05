namespace FlexibleStrategyFramework.Abstractions;

/// <summary>
/// Base interface for all strategies
/// </summary>
public interface IStrategy
{
    /// <summary>
    /// Name of the strategy
    /// </summary>
    string StrategyName { get; }

    /// <summary>
    /// Execution priority (lower = higher priority)
    /// </summary>
    int Priority { get; }
}