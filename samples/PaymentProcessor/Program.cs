using FlexibleStrategyFramework;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PaymentProcessor.Contexts;
using PaymentProcessor.Strategies;
using PaymentProcessor.UseCases;
namespace PaymentProcessor;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("=== Payment Processor Sample ===");
        Console.WriteLine();

        // Setup DI container
        var services = new ServiceCollection();

        // Add logging
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // Add Flexible Strategy Framework
        services.AddFlexibleStrategyFramework(options =>
        {
            options.EnableMetrics = true;
            options.DefaultTimeout = TimeSpan.FromSeconds(60);
        });

        // Register payment strategies
        services.AddStrategy<PaymentValidationStrategy, PaymentContext>();
        services.AddStrategy<FraudDetectionStrategy, PaymentContext>();
        services.AddStrategy<GatewayCommunicationStrategy, PaymentContext>();
        services.AddStrategy<NotificationStrategy, PaymentContext>();

        // Register other services
        services.AddSingleton<IPaymentGateway, MockPaymentGateway>();
        services.AddScoped<ProcessPaymentUseCase>();
        services.AddScoped<AdvancedProcessPaymentUseCase>();

        // Build service provider
        var serviceProvider = services.BuildServiceProvider();

        // Create a scope
        using var scope = serviceProvider.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<ProcessPaymentUseCase>();
        var advancedUseCase = scope.ServiceProvider.GetRequiredService<AdvancedProcessPaymentUseCase>();

        // Test payment requests
        var testRequests = new[]
        {
                new PaymentRequest
                {
                    InvoiceId = "INV-001",
                    TenantId = "TENANT-01",
                    Amount = 150.50m,
                    CustomerEmail = "customer1@example.com"
                },
                new PaymentRequest
                {
                    InvoiceId = "INV-002",
                    TenantId = "TENANT-01",
                    Amount = 7500.00m,
                    CustomerEmail = "test@temp.com" // Suspicious email
                },
                new PaymentRequest
                {
                    InvoiceId = "INV-003",
                    TenantId = "TENANT-01",
                    Amount = -100.00m, // Invalid amount
                    CustomerEmail = "customer2@example.com"
                },
                new PaymentRequest
                {
                    InvoiceId = "INV-004",
                    TenantId = "TENANT-01",
                    Amount = 50.00m,
                    CustomerEmail = "" // Missing email
                }
            };

        // Process each request
        foreach (var request in testRequests)
        {
            Console.WriteLine();
            Console.WriteLine($"Processing payment for invoice: {request.InvoiceId}");
            Console.WriteLine($"Amount: {request.Amount} {request.Currency}");
            Console.WriteLine($"Customer: {request.CustomerEmail}");
            Console.WriteLine(new string('-', 50));

            var result = await useCase.ExecuteAsync(request);

            Console.WriteLine($"Payment ID: {result.PaymentId}");
            Console.WriteLine($"Status: {result.Status}");
            Console.WriteLine($"Success: {result.IsSuccess}");

            if (result.TransactionId != null)
                Console.WriteLine($"Transaction ID: {result.TransactionId}");

            if (result.Errors.Count > 0)
            {
                Console.WriteLine("Errors:");
                foreach (var error in result.Errors)
                    Console.WriteLine($"  ❌ {error}");
            }

            if (result.Warnings.Count > 0)
            {
                Console.WriteLine("Warnings:");
                foreach (var warning in result.Warnings)
                    Console.WriteLine($"  ⚠️  {warning}");
            }

            Console.WriteLine();
        }

        Console.WriteLine("=== Advanced Strategy Selector Example ===");
        await advancedUseCase.ExecuteAsync();

        Console.WriteLine("=== Sample Completed ===");
        Console.ReadKey();
    }
}