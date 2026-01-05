// Context for dynamic strategy execution
using FlexibleStrategyFramework;
using FlexibleStrategyFramework.Abstractions;
using FlexibleStrategyFramework.Core;
using FlexibleStrategyFramework.Extensions.DynamicScripting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public class DynamicStrategyContext : BaseContext
{
    public string StrategyType { get; set; }
    public string ScriptLanguage { get; set; }
    public string ScriptCode { get; set; }
    public Dictionary<string, object> Parameters { get; set; } = new();
    public Dictionary<string, object> Results { get; set; } = new();
}

public static class StepResultExtensions
{
    public static StepResult WithOutputData(this StepResult stepResult, string key, object value)
    {
        stepResult.OutputData ??= new System.Collections.Generic.Dictionary<string, object>();
        stepResult.OutputData[key] = value;
        return stepResult;
    }
}

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== Dynamic Strategies Sample ===");
        Console.WriteLine("Demonstrating JavaScript and Lua script execution");
        Console.WriteLine();

        var services = new ServiceCollection();

        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        services.AddFlexibleStrategyFramework();

        var serviceProvider = services.BuildServiceProvider();

        // Test 1: JavaScript Strategy
        Console.WriteLine(new string('=', 60));
        Console.WriteLine("TEST 1: JavaScript Discount Calculation");
        Console.WriteLine(new string('-', 60));

        var jsScript = File.ReadAllText("Scripts/discount.js");

        var jsContext = new DynamicStrategyContext
        {
            StrategyType = "DiscountCalculation",
            ScriptLanguage = "JavaScript",
            ScriptCode = jsScript,
            Parameters =
                {
                    ["amount"] = 1500.75m,
                    ["customerType"] = "premium",
                    ["items"] = new List<string> { "Item1", "Item2", "Item3", "Item4", "Item5", "Item6" }
                }
        };

        var jsStrategy = new JavaScriptStrategy<DynamicStrategyContext>(
            "DiscountCalculation",
            jsScript);

        var jsResult = await jsStrategy.ExecuteAsync(jsContext);

        Console.WriteLine($"Success: {jsResult.IsSuccess}");
        Console.WriteLine($"Message: {jsResult.Message}");

        if (jsResult.OutputData != null)
        {
            Console.WriteLine("Discount Calculation Results:");
            foreach (var kvp in jsResult.OutputData)
            {
                Console.WriteLine($"  {kvp.Key}: {kvp.Value}");
            }
        }

        // Test 2: Lua Validation Strategy
        Console.WriteLine();
        Console.WriteLine(new string('=', 60));
        Console.WriteLine("TEST 2: Lua Order Validation");
        Console.WriteLine(new string('-', 60));

        var luaScript = File.ReadAllText("Scripts/validation.lua");

        var luaContext = new DynamicStrategyContext
        {
            StrategyType = "OrderValidation",
            ScriptLanguage = "Lua",
            ScriptCode = luaScript,
            Parameters =
                {
                    ["amount"] = 125000.00m,
                    ["customerEmail"] = "customer@example.com",
                    ["items"] = new List<Dictionary<string, object>>
                    {
                        new() { ["id"] = "ITEM001", ["name"] = "Product A", ["price"] = 500.00m },
                        new() { ["id"] = "ITEM002", ["name"] = "Product B", ["price"] = 750.00m }
                    }
                }
        };

        var luaStrategy = new LuaStrategy<DynamicStrategyContext>(
            "OrderValidation",
            luaScript);

        var luaResult = await luaStrategy.ExecuteAsync(luaContext);

        Console.WriteLine($"Success: {luaResult.IsSuccess}");
        Console.WriteLine($"Message: {luaResult.Message}");

        if (luaResult.OutputData != null)
        {
            Console.WriteLine("Validation Results:");

            var validationResult = luaResult.OutputData as Dictionary<string, object>;
            if (validationResult != null)
            {
                Console.WriteLine($"  IsValid: {validationResult.GetValueOrDefault("isValid")}");

                if (validationResult.TryGetValue("errors", out var errors) && errors is List<object> errorList && errorList.Count > 0)
                {
                    Console.WriteLine("  Errors:");
                    foreach (var error in errorList)
                        Console.WriteLine($"    ❌ {error}");
                }

                if (validationResult.TryGetValue("warnings", out var warnings) && warnings is List<object> warningList && warningList.Count > 0)
                {
                    Console.WriteLine("  Warnings:");
                    foreach (var warning in warningList)
                        Console.WriteLine($"    ⚠️  {warning}");
                }
            }
        }

        // Test 3: Dynamic Strategy Pipeline
        Console.WriteLine();
        Console.WriteLine(new string('=', 60));
        Console.WriteLine("TEST 3: Mixed Pipeline (C# + JavaScript + Lua)");
        Console.WriteLine(new string('-', 60));

        var mixedContext = new DynamicStrategyContext
        {
            StrategyType = "OrderProcessing",
            Parameters =
                {
                    ["orderId"] = "ORD-2024-001",
                    ["customerId"] = "CUST-001",
                    ["amount"] = 2500.00m,
                    ["items"] = 8,
                    ["customerType"] = "vip",
                    ["region"] = "US"
                }
        };

        // Create a pipeline builder
        using var scope = serviceProvider.CreateScope();
        var builder = new FlexibleStrategyFramework.Core.StrategyBuilder<DynamicStrategyContext>(
            scope.ServiceProvider);

        var pipelineResult = await builder
            .AddStep("InitialValidation", async ctx =>
            {
                Console.WriteLine("Step 1: Initial Validation (C#)");
                await Task.Delay(50);

                var amount = Convert.ToDecimal(ctx.Parameters["amount"]);
                if (amount > 50000)
                    return StepResult.Failure("Amount exceeds maximum limit");

                return StepResult.Success("Initial validation passed");
            })
            .AddStep(jsStrategy) // JavaScript strategy
            .AddStep(luaStrategy) // Lua strategy
            .AddStep("FinalProcessing", async ctx =>
            {
                Console.WriteLine("Step 4: Final Processing (C#)");
                await Task.Delay(50);

                // Combine results from dynamic strategies
                ctx.Results["processingComplete"] = true;
                ctx.Results["processedAt"] = DateTime.UtcNow;

                return StepResult.Success("Order processing completed")
                    .WithOutputData("finalResults", ctx.Results);
            })
            .ExecuteAsync(mixedContext);

        Console.WriteLine();
        Console.WriteLine("Pipeline Results:");
        Console.WriteLine($"Success: {pipelineResult.IsSuccess}");
        Console.WriteLine($"Steps Executed: {pipelineResult.Data.Count}");

        if (!pipelineResult.IsSuccess && pipelineResult.Errors.Any())
        {
            Console.WriteLine("Errors:");
            foreach (var error in pipelineResult.Errors)
                Console.WriteLine($"  ❌ {error}");
        }

        Console.WriteLine();
        Console.WriteLine(new string('=', 60));
        Console.WriteLine("=== Sample Completed ===");
        Console.WriteLine("Key Takeaways:");
        Console.WriteLine("1. JavaScript and Lua scripts can be executed as strategies");
        Console.WriteLine("2. Dynamic strategies allow business rules to be modified without recompilation");
        Console.WriteLine("3. Mixed pipelines combine C#, JavaScript, and Lua strategies");
        Console.WriteLine("4. Scripts can be loaded from files or databases at runtime");
        Console.ReadKey();
    }
}