namespace FlexibleStrategyFramework.Abstractions;

/// <summary>
/// Represents the execution context for strategy pipelines
/// </summary>
public interface IContext
{
    /// <summary>
    /// Unique identifier for the context
    /// </summary>
    string ContextId { get; }

    /// <summary>
    /// When the context was created
    /// </summary>
    System.DateTime CreatedAt { get; }

    /// <summary>
    /// Data storage for sharing information between strategies
    /// </summary>
    Dictionary<string, object> Data { get; }

    /// <summary>
    /// Gets data from the context with a specified key
    /// </summary>
    /// <typeparam name="T">Type of data to retrieve</typeparam>
    /// <param name="key">Data key</param>
    /// <param name="defaultValue">Default value if key doesn't exist</param>
    /// <returns>The data value or default</returns>
    T GetData<T>(string key, T defaultValue = default);

    /// <summary>
    /// Sets data in the context
    /// </summary>
    /// <param name="key">Data key</param>
    /// <param name="value">Data value</param>
    void SetData(string key, object value);

    /// <summary>
    /// Checks if data with specified key exists
    /// </summary>
    /// <param name="key">Data key</param>
    /// <returns>True if data exists</returns>
    bool HasData(string key);
}