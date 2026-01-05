// Context for report generation
using FlexibleStrategyFramework;
using FlexibleStrategyFramework.Abstractions;
using FlexibleStrategyFramework.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text;

public class ReportGenerationContext : BaseContext
{
    public string ReportId { get; set; }
    public ReportType ReportType { get; set; }
    public string TenantId { get; set; }
    public DateRange DateRange { get; set; }
    public ReportFormat Format { get; set; }
    public Dictionary<string, object> ReportData { get; set; } = new();
    public byte[] GeneratedReport { get; set; }
    public string FileName { get; set; }
    public List<string> DataSources { get; set; } = new();
}

public enum ReportType
{
    Sales,
    Inventory,
    Financial,
    Customer,
    Performance
}

public enum ReportFormat
{
    PDF,
    Excel,
    HTML,
    CSV,
    JSON
}

public class DateRange
{
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public TimeSpan Duration => EndDate - StartDate;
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

// Strategies for report generation
public class DataValidationStrategy : IStrategyStep<ReportGenerationContext>
{
    public string StrategyName => "Data Validation";
    public string StepName => "DataValidation";
    public int Priority => 100;

    public async Task<StepResult> ExecuteAsync(ReportGenerationContext context)
    {
        Console.WriteLine($"Validating data for {context.ReportType} report...");
        await Task.Delay(100);

        if (context.DateRange == null)
            return StepResult.Failure("Date range is required");

        if (context.DateRange.StartDate > context.DateRange.EndDate)
            return StepResult.Failure("Start date cannot be after end date");

        if (context.DateRange.Duration > TimeSpan.FromDays(365))
            return StepResult.Success("Date range is large - report may take longer")
                .WithOutputData("Warning", "Large date range detected");

        return StepResult.Success("Data validation passed");
    }
}

public class DataCollectionStrategy : IStrategyStep<ReportGenerationContext>
{
    public string StrategyName => "Data Collection";
    public string StepName => "DataCollection";
    public int Priority => 200;

    public async Task<StepResult> ExecuteAsync(ReportGenerationContext context)
    {
        Console.WriteLine($"Collecting data for {context.ReportType} report ({context.DateRange.StartDate:yyyy-MM-dd} to {context.DateRange.EndDate:yyyy-MM-dd})...");
        await Task.Delay(200);

        // Simulate data collection from different sources
        var dataSources = new List<string> { "Database", "API", "FileSystem", "Cache" };
        context.DataSources = dataSources;

        // Generate mock data based on report type
        var reportData = new Dictionary<string, object>();
        var random = new Random();

        switch (context.ReportType)
        {
            case ReportType.Sales:
                reportData["TotalSales"] = random.Next(10000, 1000000);
                reportData["AverageOrderValue"] = random.Next(50, 500);
                reportData["NumberOfOrders"] = random.Next(100, 10000);
                reportData["TopProducts"] = new[] { "Product A", "Product B", "Product C" };
                break;

            case ReportType.Inventory:
                reportData["TotalItems"] = random.Next(1000, 100000);
                reportData["LowStockItems"] = random.Next(5, 50);
                reportData["OutOfStockItems"] = random.Next(0, 10);
                reportData["InventoryValue"] = random.Next(50000, 5000000);
                break;

            case ReportType.Financial:
                reportData["Revenue"] = random.Next(100000, 10000000);
                reportData["Expenses"] = random.Next(50000, 5000000);
                reportData["Profit"] = random.Next(50000, 5000000);
                reportData["CashFlow"] = random.Next(-100000, 100000);
                break;
        }

        context.ReportData = reportData;

        return StepResult.Success($"Data collected from {dataSources.Count} sources")
            .WithOutputData("DataSources", dataSources)
            .WithOutputData("DataPoints", reportData.Count);
    }
}

public class ReportGenerationStrategy : IStrategyStep<ReportGenerationContext>
{
    public string StrategyName => "Report Generation";
    public string StepName => "ReportGeneration";
    public int Priority => 300;

    public async Task<StepResult> ExecuteAsync(ReportGenerationContext context)
    {
        Console.WriteLine($"Generating {context.ReportType} report in {context.Format} format...");
        await Task.Delay(150);

        // Generate report based on format
        string reportContent = GenerateReportContent(context);
        byte[] reportBytes = Encoding.UTF8.GetBytes(reportContent);

        context.GeneratedReport = reportBytes;
        context.FileName = $"{context.ReportType}_{DateTime.Now:yyyyMMdd_HHmmss}.{context.Format.ToString().ToLower()}";

        return StepResult.Success($"Report generated in {context.Format} format")
            .WithOutputData("FileSize", reportBytes.Length)
            .WithOutputData("FileName", context.FileName);
    }

    private string GenerateReportContent(ReportGenerationContext context)
    {
        return context.Format switch
        {
            ReportFormat.HTML => GenerateHtmlReport(context),
            ReportFormat.CSV => GenerateCsvReport(context),
            ReportFormat.JSON => GenerateJsonReport(context),
            ReportFormat.PDF => $"PDF Report: {context.ReportType}\n{string.Join("\n", context.ReportData.Select(kvp => $"{kvp.Key}: {kvp.Value}"))}",
            ReportFormat.Excel => $"Excel Report: {context.ReportType}\n{string.Join("\n", context.ReportData.Select(kvp => $"{kvp.Key}: {kvp.Value}"))}",
            _ => $"Report: {context.ReportType}\n{string.Join("\n", context.ReportData.Select(kvp => $"{kvp.Key}: {kvp.Value}"))}"
        };
    }

    private string GenerateHtmlReport(ReportGenerationContext context)
    {
        return $@"
                <!DOCTYPE html>
                <html>
                <head>
                    <title>{context.ReportType} Report</title>
                    <style>
                        body {{ font-family: Arial, sans-serif; margin: 40px; }}
                        .header {{ background: #4a90e2; color: white; padding: 20px; }}
                        .data {{ margin: 20px 0; }}
                        .metric {{ background: #f5f5f5; padding: 10px; margin: 5px; }}
                    </style>
                </head>
                <body>
                    <div class='header'>
                        <h1>{context.ReportType} Report</h1>
                        <p>Generated: {DateTime.Now:yyyy-MM-dd HH:mm}</p>
                        <p>Period: {context.DateRange.StartDate:yyyy-MM-dd} to {context.DateRange.EndDate:yyyy-MM-dd}</p>
                    </div>
                    <div class='data'>
                        {string.Join("\n", context.ReportData.Select(kvp => $"<div class='metric'><strong>{kvp.Key}:</strong> {kvp.Value}</div>"))}
                    </div>
                </body>
                </html>";
    }

    private string GenerateCsvReport(ReportGenerationContext context)
    {
        var csv = new StringBuilder();
        csv.AppendLine("Metric,Value");
        foreach (var kvp in context.ReportData)
        {
            csv.AppendLine($"{kvp.Key},{kvp.Value}");
        }
        return csv.ToString();
    }

    private string GenerateJsonReport(ReportGenerationContext context)
    {
        var json = new System.Text.Json.JsonSerializerOptions { WriteIndented = true };
        return System.Text.Json.JsonSerializer.Serialize(new
        {
            ReportType = context.ReportType.ToString(),
            GeneratedAt = DateTime.UtcNow,
            DateRange = new { context.DateRange.StartDate, context.DateRange.EndDate },
            Data = context.ReportData
        }, json);
    }
}

public class CompressionStrategy : IStrategyStep<ReportGenerationContext>
{
    public string StrategyName => "Compression";
    public string StepName => "Compression";
    public int Priority => 400;

    public async Task<StepResult> ExecuteAsync(ReportGenerationContext context)
    {
        Console.WriteLine("Compressing report data...");
        await Task.Delay(50);

        // Simulate compression
        var originalSize = context.GeneratedReport.Length;
        var compressedSize = (int)(originalSize * 0.7); // 30% compression

        return StepResult.Success($"Report compressed from {originalSize} to {compressedSize} bytes")
            .WithOutputData("OriginalSize", originalSize)
            .WithOutputData("CompressedSize", compressedSize)
            .WithOutputData("CompressionRatio", 0.7);
    }
}

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== Report Generator Sample ===");
        Console.WriteLine("Demonstrating parallel pipeline execution");
        Console.WriteLine();

        var services = new ServiceCollection();

        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        services.AddFlexibleStrategyFramework();

        // Register report strategies
        services.AddStrategy<DataValidationStrategy, ReportGenerationContext>();
        services.AddStrategy<DataCollectionStrategy, ReportGenerationContext>();
        services.AddStrategy<ReportGenerationStrategy, ReportGenerationContext>();
        services.AddStrategy<CompressionStrategy, ReportGenerationContext>();

        var serviceProvider = services.BuildServiceProvider();

        using var scope = serviceProvider.CreateScope();
        var pipeline = scope.ServiceProvider.GetRequiredService<IStrategyPipeline<ReportGenerationContext>>();

        // Test different report scenarios
        var scenarios = new[]
        {
                new
                {
                    Type = ReportType.Sales,
                    Format = ReportFormat.HTML,
                    Parallel = true,
                    DateRange = new DateRange
                    {
                        StartDate = DateTime.Now.AddMonths(-1),
                        EndDate = DateTime.Now
                    }
                },
                new
                {
                    Type = ReportType.Financial,
                    Format = ReportFormat.PDF,
                    Parallel = false,
                    DateRange = new DateRange
                    {
                        StartDate = new DateTime(2024, 1, 1),
                        EndDate = new DateTime(2024, 12, 31)
                    }
                },
                new
                {
                    Type = ReportType.Inventory,
                    Format = ReportFormat.CSV,
                    Parallel = true,
                    DateRange = new DateRange
                    {
                        StartDate = DateTime.Now.AddDays(-7),
                        EndDate = DateTime.Now
                    }
                }
            };

        foreach (var scenario in scenarios)
        {
            Console.WriteLine();
            Console.WriteLine(new string('=', 60));
            Console.WriteLine($"Generating {scenario.Type} Report");
            Console.WriteLine($"Format: {scenario.Format}");
            Console.WriteLine($"Parallel Execution: {scenario.Parallel}");
            Console.WriteLine($"Period: {scenario.DateRange.StartDate:yyyy-MM-dd} to {scenario.DateRange.EndDate:yyyy-MM-dd}");
            Console.WriteLine(new string('-', 60));

            var context = new ReportGenerationContext
            {
                ReportId = $"REP-{Guid.NewGuid():N}",
                ReportType = scenario.Type,
                TenantId = "TENANT-01",
                DateRange = scenario.DateRange,
                Format = scenario.Format
            };

            var config = new PipelineConfiguration
            {
                RequiredSteps = new List<string>
                    {
                        "DataValidation",
                        "DataCollection",
                        "ReportGeneration",
                        "Compression"
                    },
                EnableParallelExecution = scenario.Parallel,
                StopOnFirstFailure = true,
                Timeout = TimeSpan.FromSeconds(30)
            };

            var stopwatch = System.Diagnostics.Stopwatch.StartNew();
            var result = await pipeline.ExecuteAsync(context, config);
            stopwatch.Stop();

            Console.WriteLine();
            Console.WriteLine("=== Report Generation Results ===");
            Console.WriteLine($"Success: {result.IsSuccess}");
            Console.WriteLine($"Duration: {stopwatch.Elapsed.TotalSeconds:F2} seconds");
            Console.WriteLine($"File: {context.FileName}");
            Console.WriteLine($"Size: {context.GeneratedReport?.Length ?? 0} bytes");

            if (result.Errors.Any())
            {
                Console.WriteLine("Errors:");
                foreach (var error in result.Errors)
                    Console.WriteLine($"  ❌ {error}");
            }

            // Show step execution times
            Console.WriteLine("Step Execution Times:");
            foreach (var stepResult in result.StepResults)
            {
                Console.WriteLine($"  {stepResult.Key}: {stepResult.Value.ExecutionTime.TotalMilliseconds:F0}ms");
            }

            // Show collected data
            if (context.ReportData.Any())
            {
                Console.WriteLine("Report Data:");
                foreach (var kvp in context.ReportData.Take(5))
                {
                    Console.WriteLine($"  {kvp.Key}: {kvp.Value}");
                }

                if (context.ReportData.Count > 5)
                    Console.WriteLine($"  ... and {context.ReportData.Count - 5} more metrics");
            }
        }

        Console.WriteLine();
        Console.WriteLine(new string('=', 60));
        Console.WriteLine("=== Sample Completed ===");
        Console.WriteLine("Key Takeaways:");
        Console.WriteLine("1. Parallel execution reduces total time for independent steps");
        Console.WriteLine("2. Sequential execution ensures data dependencies are met");
        Console.WriteLine("3. Pipeline configuration is flexible per use case");
        Console.ReadKey();
    }
}