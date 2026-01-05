// Simple context for invoice validation
using FlexibleStrategyFramework;
using FlexibleStrategyFramework.Abstractions;
using FlexibleStrategyFramework.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

public class InvoiceValidationContext : BaseContext
{
    public string InvoiceId { get; set; }
    public string TenantId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime IssueDate { get; set; }
    public DateTime DueDate { get; set; }
    public string CustomerId { get; set; }
    public List<InvoiceLine> Lines { get; set; } = new List<InvoiceLine>();
    public bool IsValid { get; set; }
    public List<string> ValidationErrors { get; set; } = new List<string>();
}

public class InvoiceLine
{
    public string Description { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice => Quantity * UnitPrice;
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
        Console.WriteLine("=== Invoice Validator Sample ===");
        Console.WriteLine("Demonstrating StrategyBuilder for simple workflows");
        Console.WriteLine();

        var services = new ServiceCollection();

        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Debug);
        });

        services.AddFlexibleStrategyFramework();

        var serviceProvider = services.BuildServiceProvider();

        // Create an invoice validation context
        var context = new InvoiceValidationContext
        {
            InvoiceId = "INV-2024-001",
            TenantId = "COMPANY-01",
            Amount = 1500.75m,
            IssueDate = DateTime.Now.AddDays(-5),
            DueDate = DateTime.Now.AddDays(30),
            CustomerId = "CUST-001",
            Lines = new List<InvoiceLine>
                {
                    new InvoiceLine { Description = "Web Design", Quantity = 10, UnitPrice = 75.00m },
                    new InvoiceLine { Description = "Hosting", Quantity = 1, UnitPrice = 750.75m }
                }
        };

        // Use StrategyBuilder for simple workflow
        var builder = new StrategyBuilder<InvoiceValidationContext>(serviceProvider);

        var result = await builder
            .AddStep("BasicValidation", async ctx =>
            {
                Console.WriteLine("Step 1: Basic validation...");
                await Task.Delay(50);

                if (ctx.Amount <= 0)
                    return StepResult.Failure("Invoice amount must be positive");

                if (ctx.DueDate < ctx.IssueDate)
                    return StepResult.Failure("Due date cannot be before issue date");

                return StepResult.Success("Basic validation passed");
            })
            .AddStep("AmountCalculation", async ctx =>
            {
                Console.WriteLine("Step 2: Verifying amount calculation...");
                await Task.Delay(50);

                var calculatedTotal = ctx.Lines.Sum(line => line.TotalPrice);

                if (Math.Abs(calculatedTotal - ctx.Amount) > 0.01m)
                {
                    //return StepResult.Failure($"Amount mismatch. Calculated: {calculatedTotal}, Invoice: {ctx.Amount}")
                    //    .WithOutputData("CalculatedAmount", calculatedTotal);

                    var stepResult = StepResult.Failure($"Amount mismatch. Calculated: {calculatedTotal}, Invoice: {ctx.Amount}");

                    stepResult.OutputData["CalculatedAmount"] = calculatedTotal;
                    return stepResult;
                }

                return StepResult.Success("Amount calculation verified");
            })
            .AddStep("BusinessRules", async ctx =>
            {
                Console.WriteLine("Step 3: Applying business rules...");
                await Task.Delay(50);

                // Check for large invoices requiring approval
                if (ctx.Amount > 10000)
                {
                    return StepResult.Success("Large invoice - requires manager approval")
                        .WithOutputData("RequiresApproval", true)
                        .WithOutputData("ApprovalLevel", "Manager");
                }

                // Check for overdue terms
                if ((ctx.DueDate - ctx.IssueDate).TotalDays > 90)
                {
                    return StepResult.Success("Long payment terms - flagged for review")
                        .WithOutputData("RequiresReview", true)
                        .WithOutputData("ReviewReason", "Long payment terms");
                }

                return StepResult.Success("Business rules applied");
            })
            .AddStep("FinalValidation", async ctx =>
            {
                Console.WriteLine("Step 4: Final validation...");
                await Task.Delay(50);

                ctx.IsValid = true;
                return StepResult.Success("Invoice fully validated and approved");
            })
            .ExecuteAsync(context);

        Console.WriteLine();
        Console.WriteLine("=== Validation Results ===");
        Console.WriteLine($"Invoice: {context.InvoiceId}");
        Console.WriteLine($"Valid: {result.IsSuccess}");
        Console.WriteLine($"Total Amount: {context.Amount}");

        if (!result.IsSuccess)
        {
            Console.WriteLine("Errors:");
            foreach (var error in result.Errors)
                Console.WriteLine($"  ❌ {error}");
        }

        Console.WriteLine();
        Console.WriteLine("=== Sample Completed ===");
        Console.ReadKey();
    }
}