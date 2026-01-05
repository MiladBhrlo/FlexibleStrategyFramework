using FlexibleStrategyFramework.Abstractions;
using Jint;
using Jint.Native;
using Jint.Runtime;

namespace FlexibleStrategyFramework.Extensions.DynamicScripting;

/// <summary>
/// Strategy step that executes JavaScript code
/// </summary>
/// <typeparam name="TContext">Type of context</typeparam>
public class JavaScriptStrategy<TContext> : IStrategyStep<TContext>
    where TContext : IContext
{
    private readonly string _script;
    private readonly Engine _engine;

    /// <inheritdoc/>
    public string StrategyName { get; }

    /// <inheritdoc/>
    public string StepName { get; }

    /// <inheritdoc/>
    public int Priority { get; set; } = 100;

    /// <summary>
    /// Initializes a new instance of JavaScriptStrategy
    /// </summary>
    public JavaScriptStrategy(string stepName, string script)
    {
        StepName = stepName;
        StrategyName = $"JavaScript:{stepName}";
        _script = script;
        _engine = new Engine(cfg => cfg.AllowClr());
    }

    /// <inheritdoc/>
    public async Task<StepResult> ExecuteAsync(TContext context)
    {
        try
        {
            // Convert context to dictionary for JavaScript access
            var contextDict = new Dictionary<string, object>
            {
                ["ContextId"] = context.ContextId,
                ["CreatedAt"] = context.CreatedAt,
                ["Data"] = context.Data
            };

            // Set context in JavaScript engine
            _engine.SetValue("context", contextDict);

            // Execute script and get the last evaluated value
            var result = _engine.Evaluate(_script);

            // Convert JavaScript result to StepResult
            return ConvertToStepResult(result);
        }
        catch (JavaScriptException jsEx)
        {
            return StepResult.Failure($"JavaScript error: {jsEx.Message}");
        }
        catch (Exception ex)
        {
            return StepResult.Failure($"JavaScript execution failed: {ex.Message}");
        }
    }

    private StepResult ConvertToStepResult(JsValue jsValue)
    {
        if (jsValue.IsObject())
        {
            var obj = jsValue.AsObject();

            var isSuccess = obj.Get("isSuccess");
            if (isSuccess != JsValue.Undefined && isSuccess.IsBoolean())
            {
                var message = obj.Get("message");
                var shouldContinue = obj.Get("shouldContinue");

                return new StepResult
                {
                    IsSuccess = isSuccess.AsBoolean(),
                    Message = message.IsString() ? message.AsString() : null,
                    ShouldContinue = shouldContinue.IsBoolean() ? shouldContinue.AsBoolean() : true,
                    OutputData = ExtractOutputData(obj)
                };
            }
        }
        else if (jsValue.IsBoolean())
        {
            return jsValue.AsBoolean()
                ? StepResult.Success()
                : StepResult.Failure("Script returned false");
        }

        // Default success if script doesn't return specific result
        return StepResult.Success("JavaScript script executed successfully");
    }

    private Dictionary<string, object> ExtractOutputData(Jint.Native.Object.ObjectInstance obj)
    {
        var outputData = new Dictionary<string, object>();

        if (obj.Get("outputData").IsObject())
        {
            var outputObj = obj.Get("outputData").AsObject();
            var properties = outputObj.GetOwnProperties();

            foreach (var property in properties)
            {
                var key = property.Key.AsString();
                var value = property.Value.Value;

                if (value.IsString())
                    outputData[key] = value.AsString();
                else if (value.IsNumber())
                    outputData[key] = value.AsNumber();
                else if (value.IsBoolean())
                    outputData[key] = value.AsBoolean();
                else if (value.IsObject())
                    outputData[key] = value.ToObject();
            }
        }

        return outputData;
    }
}

/// <summary>
/// Factory for creating JavaScript strategies
/// </summary>
public static class JavaScriptStrategyFactory
{
    /// <summary>
    /// Creates a new JavaScript strategy
    /// </summary>
    public static JavaScriptStrategy<TContext> Create<TContext>(
        string stepName,
        string script,
        int priority = 100)
        where TContext : IContext
    {
        return new JavaScriptStrategy<TContext>(stepName, script)
        {
            Priority = priority
        };
    }
}