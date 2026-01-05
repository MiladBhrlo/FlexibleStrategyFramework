using FlexibleStrategyFramework.Abstractions;

namespace FlexibleStrategyFramework.Core;

/// <summary>
/// Base implementation of IContext
/// </summary>
public abstract class BaseContext : IContext
{
    /// <inheritdoc/>
    public string ContextId { get; set; } = Guid.NewGuid().ToString();

    /// <inheritdoc/>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <inheritdoc/>
    public Dictionary<string, object> Data { get; set; } = new();

    /// <inheritdoc/>
    public T GetData<T>(string key, T defaultValue = default)
    {
        if (Data.TryGetValue(key, out var value) && value is T typedValue)
            return typedValue;

        return defaultValue;
    }

    /// <inheritdoc/>
    public void SetData(string key, object value)
        => Data[key] = value;

    /// <inheritdoc/>
    public bool HasData(string key)
        => Data.ContainsKey(key);

    /// <summary>
    /// Merges additional data into the context
    /// </summary>
    /// <param name="additionalData">Data to merge</param>
    public void MergeData(Dictionary<string, object> additionalData)
    {
        foreach (var kvp in additionalData)
        {
            Data[kvp.Key] = kvp.Value;
        }
    }
}