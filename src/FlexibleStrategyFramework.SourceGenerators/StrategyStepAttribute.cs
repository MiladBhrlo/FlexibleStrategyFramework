namespace FlexibleStrategyFramework.SourceGenerators;

/// <summary>
/// Attribute to mark classes as strategy steps for automatic registration
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
[System.CodeDom.Compiler.GeneratedCode("FlexibleStrategyFramework.SourceGenerators", "1.0.0")]
public sealed class StrategyStepAttribute : Attribute
{
    /// <summary>
    /// Type of context this strategy step works with
    /// </summary>
    public Type ContextType { get; }

    /// <summary>
    /// Execution priority (lower = higher priority)
    /// </summary>
    public int Priority { get; set; } = 100;

    /// <summary>
    /// Step name (defaults to class name)
    /// </summary>
    public string StepName { get; set; }

    /// <summary>
    /// Service lifetime for DI registration
    /// </summary>
    public ServiceLifetime Lifetime { get; set; } = ServiceLifetime.Transient;

    /// <summary>
    /// Initializes a new instance of StrategyStepAttribute
    /// </summary>
    /// <param name="contextType">Type of context</param>
    public StrategyStepAttribute(Type contextType)
    {
        ContextType = contextType ?? throw new ArgumentNullException(nameof(contextType));
        StepName = string.Empty;
    }
}