using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace FlexibleStrategyFramework.Extensions.Monitoring;

/// <summary>
/// Collects metrics for strategy execution
/// </summary>
public interface IStrategyMetricsCollector
{
    /// <summary>
    /// Records strategy execution metrics
    /// </summary>
    void RecordExecution(string strategyName, TimeSpan duration, bool success);

    /// <summary>
    /// Gets metrics for a specific strategy
    /// </summary>
    StrategyMetrics GetMetrics(string strategyName);

    /// <summary>
    /// Gets all collected metrics
    /// </summary>
    IReadOnlyDictionary<string, StrategyMetrics> GetAllMetrics();

    /// <summary>
    /// Resets all metrics
    /// </summary>
    void ResetMetrics();
}

/// <summary>
/// Strategy execution metrics
/// </summary>
public class StrategyMetrics
{
    /// <summary>
    /// Strategy name
    /// </summary>
    public string StrategyName { get; set; }

    /// <summary>
    /// Total execution count
    /// </summary>
    public long TotalExecutions { get; set; }

    /// <summary>
    /// Successful execution count
    /// </summary>
    public long SuccessfulExecutions { get; set; }

    /// <summary>
    /// Failed execution count
    /// </summary>
    public long FailedExecutions { get; set; }

    /// <summary>
    /// Average execution time
    /// </summary>
    public TimeSpan AverageExecutionTime { get; set; }

    /// <summary>
    /// Minimum execution time
    /// </summary>
    public TimeSpan MinExecutionTime { get; set; }

    /// <summary>
    /// Maximum execution time
    /// </summary>
    public TimeSpan MaxExecutionTime { get; set; }

    /// <summary>
    /// Total execution time
    /// </summary>
    public TimeSpan TotalExecutionTime { get; set; }

    /// <summary>
    /// Success rate (0-1)
    /// </summary>
    public double SuccessRate => TotalExecutions > 0 ? (double)SuccessfulExecutions / TotalExecutions : 0;

    /// <summary>
    /// Last execution time
    /// </summary>
    public DateTime? LastExecutionTime { get; set; }
}

/// <summary>
/// Default implementation of strategy metrics collector
/// </summary>
public class DefaultStrategyMetricsCollector : IStrategyMetricsCollector
{
    private readonly ConcurrentDictionary<string, MetricsData> _metrics = new();
    private readonly ILogger<DefaultStrategyMetricsCollector> _logger;

    private class MetricsData
    {
        public long TotalExecutions;
        public long SuccessfulExecutions;
        public long FailedExecutions;
        public long TotalTicks;
        public long MinTicks = long.MaxValue;
        public long MaxTicks = long.MinValue;
        public DateTime LastExecutionTime;
    }

    /// <summary>
    /// Initializes a new instance of DefaultStrategyMetricsCollector
    /// </summary>
    public DefaultStrategyMetricsCollector(ILogger<DefaultStrategyMetricsCollector> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc/>
    public void RecordExecution(string strategyName, TimeSpan duration, bool success)
    {
        var data = _metrics.GetOrAdd(strategyName, _ => new MetricsData());

        Interlocked.Increment(ref data.TotalExecutions);

        if (success)
            Interlocked.Increment(ref data.SuccessfulExecutions);
        else
            Interlocked.Increment(ref data.FailedExecutions);

        var ticks = duration.Ticks;
        Interlocked.Add(ref data.TotalTicks, ticks);

        // Update min and max
        long currentMin, newMin;
        do
        {
            currentMin = data.MinTicks;
            newMin = Math.Min(currentMin, ticks);
        } while (Interlocked.CompareExchange(ref data.MinTicks, newMin, currentMin) != currentMin);

        long currentMax, newMax;
        do
        {
            currentMax = data.MaxTicks;
            newMax = Math.Max(currentMax, ticks);
        } while (Interlocked.CompareExchange(ref data.MaxTicks, newMax, currentMax) != currentMax);

        data.LastExecutionTime = DateTime.UtcNow;

        _logger.LogDebug("Recorded metrics for {StrategyName}: Duration={Duration}, Success={Success}",
                         strategyName,
                         duration,
                         success);
    }

    /// <inheritdoc/>
    public StrategyMetrics GetMetrics(string strategyName)
    {
        if (_metrics.TryGetValue(strategyName, out var data))
        {
            return ConvertToMetrics(strategyName, data);
        }

        return new StrategyMetrics { StrategyName = strategyName };
    }

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, StrategyMetrics> GetAllMetrics()
    {
        return _metrics.ToDictionary(
            kvp => kvp.Key,
            kvp => ConvertToMetrics(kvp.Key, kvp.Value));
    }

    /// <inheritdoc/>
    public void ResetMetrics()
    {
        _metrics.Clear();
        _logger.LogInformation("Strategy metrics have been reset");
    }

    private StrategyMetrics ConvertToMetrics(string strategyName, MetricsData data)
    {
        var totalExecutions = Interlocked.Read(ref data.TotalExecutions);
        var successfulExecutions = Interlocked.Read(ref data.SuccessfulExecutions);
        var totalTicks = Interlocked.Read(ref data.TotalTicks);

        return new StrategyMetrics
        {
            StrategyName = strategyName,
            TotalExecutions = totalExecutions,
            SuccessfulExecutions = successfulExecutions,
            FailedExecutions = totalExecutions - successfulExecutions,
            AverageExecutionTime = totalExecutions > 0
                ? TimeSpan.FromTicks(totalTicks / totalExecutions)
                : TimeSpan.Zero,
            MinExecutionTime = data.MinTicks != long.MaxValue
                ? TimeSpan.FromTicks(data.MinTicks)
                : TimeSpan.Zero,
            MaxExecutionTime = data.MaxTicks != long.MinValue
                ? TimeSpan.FromTicks(data.MaxTicks)
                : TimeSpan.Zero,
            TotalExecutionTime = TimeSpan.FromTicks(totalTicks),
            LastExecutionTime = data.LastExecutionTime
        };
    }
}

/// <summary>
/// Performance counter-based metrics collector
/// </summary>
public class PerformanceCounterMetricsCollector : IStrategyMetricsCollector
{
    private readonly Dictionary<string, PerformanceCounter> _counters = new();
    private readonly object _lock = new();

    /// <inheritdoc/>
    public void RecordExecution(string strategyName, TimeSpan duration, bool success)
    {
        var counterName = GetCounterName(strategyName);

        lock (_lock)
        {
            if (!_counters.ContainsKey(counterName))
            {
                CreatePerformanceCounter(counterName);
            }
        }

        // Record execution time in milliseconds
        var executionTimeMs = (long)duration.TotalMilliseconds;

        // Here you would update the actual performance counters
        // This is simplified for the example
    }

    /// <inheritdoc/>
    public StrategyMetrics GetMetrics(string strategyName)
    {
        // Implementation would read from performance counters
        return new StrategyMetrics { StrategyName = strategyName };
    }

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, StrategyMetrics> GetAllMetrics()
    {
        return _counters.Keys.ToDictionary(key => key,
                                           key => GetMetrics(key));
    }

    /// <inheritdoc/>
    public void ResetMetrics()
    {
        lock (_lock)
        {
            _counters.Clear();
        }
    }

    private string GetCounterName(string strategyName)
    {
        return $"Strategy/{strategyName.Replace(" ", "_")}";
    }

    private void CreatePerformanceCounter(string counterName)
    {
        // Simplified - actual implementation would create Windows Performance Counters
        _counters[counterName] = null;
    }
}