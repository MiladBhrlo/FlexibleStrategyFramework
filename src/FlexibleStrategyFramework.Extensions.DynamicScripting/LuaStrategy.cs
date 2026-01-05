using FlexibleStrategyFramework.Abstractions;
using NLua;

namespace FlexibleStrategyFramework.Extensions.DynamicScripting;

/// <summary>
/// Strategy step that executes Lua code
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public class LuaStrategy<TContext> : IStrategyStep<TContext>
    where TContext : IContext
{
    private readonly string _script;
    private readonly Lua _lua;

    /// <inheritdoc/>
    public string StrategyName { get; }

    /// <inheritdoc/>
    public string StepName { get; }

    /// <inheritdoc/>
    public int Priority { get; set; } = 100;

    /// <summary>
    /// Initializes a new instance of LuaStrategy
    /// </summary>
    public LuaStrategy(string stepName, string script)
    {
        StepName = stepName;
        StrategyName = $"Lua:{stepName}";
        _script = script;
        _lua = new Lua();
    }

    /// <inheritdoc/>
    public async Task<StepResult> ExecuteAsync(TContext context)
    {
        try
        {
            // Set context in Lua
            _lua["context"] = new
            {
                ContextId = context.ContextId,
                CreatedAt = context.CreatedAt,
                Data = context.Data
            };

            // Execute script
            _lua.DoString(_script);

            // Get result from Lua
            var result = _lua["result"] as LuaTable;

            if (result != null)
            {
                var stepResult = new StepResult();

                // Extract isSuccess
                if (result["isSuccess"] is bool isSuccess)
                    stepResult.IsSuccess = isSuccess;
                else
                    stepResult.IsSuccess = true; // Default to success if not specified

                // Extract message
                stepResult.Message = result["message"]?.ToString();

                // Extract shouldContinue
                if (result["shouldContinue"] is bool shouldContinue)
                    stepResult.ShouldContinue = shouldContinue;

                // Extract outputData
                if (result["outputData"] is LuaTable outputDataTable)
                {
                    stepResult.OutputData = ConvertLuaTableToDictionary(outputDataTable);
                }

                return stepResult;
            }

            return StepResult.Success("Lua script executed successfully");
        }
        catch (Exception ex)
        {
            return StepResult.Failure($"Lua execution failed: {ex.Message}");
        }
    }

    private Dictionary<string, object> ConvertLuaTableToDictionary(LuaTable table)
    {
        var dict = new Dictionary<string, object>();

        foreach (var key in table.Keys)
        {
            var value = table[key];

            if (value is LuaTable nestedTable)
                dict[key.ToString()] = ConvertLuaTableToDictionary(nestedTable);
            else
                dict[key.ToString()] = value;
        }

        return dict;
    }
}

/// <summary>
/// Factory for creating Lua strategies
/// </summary>
public static class LuaStrategyFactory
{
    /// <summary>
    /// Creates a new Lua strategy
    /// </summary>
    public static LuaStrategy<TContext> Create<TContext>(
        string stepName,
        string script,
        int priority = 100)
        where TContext : IContext
    {
        return new LuaStrategy<TContext>(stepName, script)
        {
            Priority = priority
        };
    }
}