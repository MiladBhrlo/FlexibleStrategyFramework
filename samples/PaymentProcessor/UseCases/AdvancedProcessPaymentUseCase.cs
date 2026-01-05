using FlexibleStrategyFramework.Abstractions;
using FlexibleStrategyFramework.Core;
using Microsoft.Extensions.Logging;
using PaymentProcessor.Contexts;

namespace PaymentProcessor.UseCases;

public class AdvancedProcessPaymentUseCase
{
    private readonly IStrategyPipeline<PaymentContext> _pipeline;
    private readonly ILogger<AdvancedProcessPaymentUseCase> _logger;

    public AdvancedProcessPaymentUseCase(IStrategyPipeline<PaymentContext> pipeline,
                                 ILogger<AdvancedProcessPaymentUseCase> logger)
    {
        _pipeline = pipeline;
        _logger = logger;
    }

    public async Task ExecuteAsync()
    {
        Console.WriteLine("=== Advanced Payment Processing Example ===");
        Console.WriteLine("Using Strategy Selector Pattern");
        Console.WriteLine();

        // 1. ایجاد استراتژی‌های پایه
        var creditCardStrategy = new DelegateStrategyStep<AdvancedPaymentContext>(
            "CreditCardProcessing",
            async ctx =>
            {
                Console.WriteLine("Processing credit card payment...");
                await Task.Delay(100);
                ctx.Fee = ctx.Amount * 0.02m; // 2% fee for credit card
                return StepResult.Success("Credit card processed");
            });

        var bankTransferStrategy = new DelegateStrategyStep<AdvancedPaymentContext>(
            "BankTransferProcessing",
            async ctx =>
            {
                Console.WriteLine("Processing bank transfer...");
                await Task.Delay(150);
                ctx.Fee = ctx.Amount * 0.01m; // 1% fee for bank transfer
                return StepResult.Success("Bank transfer processed");
            });

        var digitalWalletStrategy = new DelegateStrategyStep<AdvancedPaymentContext>(
            "DigitalWalletProcessing",
            async ctx =>
            {
                Console.WriteLine("Processing digital wallet payment...");
                await Task.Delay(50);
                ctx.Fee = ctx.Amount * 0.015m; // 1.5% fee for digital wallet
                return StepResult.Success("Digital wallet processed");
            });

        // 2. ایجاد Selector برای انتخاب روش پرداخت
        var paymentMethodSelector = StrategySelectorBuilder
            .Create<AdvancedPaymentContext>("PaymentMethodSelector")

            .AddConditionalStrategy(
                ctx => Task.FromResult(ctx.PaymentMethod == "CreditCard"),
                creditCardStrategy)

            .AddConditionalStrategy(
                ctx => Task.FromResult(ctx.PaymentMethod == "BankTransfer"),
                bankTransferStrategy)

            .AddConditionalStrategy(
                ctx => Task.FromResult(ctx.PaymentMethod == "DigitalWallet"),
                digitalWalletStrategy)

            .DefaultStrategy = new DelegateStrategyStep<AdvancedPaymentContext>(
                "DefaultProcessing",
                async ctx =>
                {
                    Console.WriteLine("Using default payment processing...");
                    ctx.Fee = ctx.Amount * 0.03m;
                    return StepResult.Success("Default processing completed");
                });

        // 3. ایجاد Selector برای تخفیف بر اساس نوع مشتری
        var discountSelector = StrategySelectorBuilder
            .Create<AdvancedPaymentContext>("DiscountSelector")

            .AddConditionalStrategy(
                ctx => Task.FromResult(ctx.CustomerType == "VIP" && ctx.CustomerTenureMonths > 12),
                new DelegateStrategyStep<AdvancedPaymentContext>(
                    "VIPDiscount",
                    async ctx =>
                    {
                        ctx.Discount = ctx.Amount * 0.15m; // 15% for loyal VIPs
                        return StepResult.Success("Applied VIP discount");
                    }))

            .AddConditionalStrategy(
                ctx => Task.FromResult(ctx.CustomerType == "VIP"),
                new DelegateStrategyStep<AdvancedPaymentContext>(
                    "NewVIPDiscount",
                    async ctx =>
                    {
                        ctx.Discount = ctx.Amount * 0.10m; // 10% for new VIPs
                        return StepResult.Success("Applied new VIP discount");
                    }))

            .AddConditionalStrategy(
                ctx => Task.FromResult(ctx.CustomerType == "Premium"),
                new DelegateStrategyStep<AdvancedPaymentContext>(
                    "PremiumDiscount",
                    async ctx =>
                    {
                        ctx.Discount = ctx.Amount * 0.05m; // 5% for Premium
                        return StepResult.Success("Applied premium discount");
                    }))

            .DefaultStrategy = new DelegateStrategyStep<AdvancedPaymentContext>(
                "NoDiscount",
                async ctx =>
                {
                    ctx.Discount = 0;
                    return StepResult.Success("No discount applied");
                });

        // 4. ایجاد Selector برای مسیر پردازش بر اساس کشور و مبلغ
        var processingRouteSelector = StrategySelectorBuilder
            .Create<AdvancedPaymentContext>("ProcessingRouteSelector")

            .AddConditionalStrategy(
                ctx => Task.FromResult(
                    ctx.Country == "US" &&
                    ctx.Amount > 10000 &&
                    ctx.PaymentMethod == "CreditCard"),
                new DelegateStrategyStep<AdvancedPaymentContext>(
                    "HighValueUSRoute",
                    async ctx =>
                    {
                        ctx.ProcessingRoute = "HighValue_US_Processor";
                        Console.WriteLine("Using high-value US processor route");
                        return StepResult.Success();
                    }))

            .AddConditionalStrategy(
                ctx => Task.FromResult(ctx.Country == "IR"),
                new DelegateStrategyStep<AdvancedPaymentContext>(
                    "IranRoute",
                    async ctx =>
                    {
                        ctx.ProcessingRoute = "Local_Iranian_Processor";
                        Console.WriteLine("Using Iranian local processor");
                        return StepResult.Success();
                    }))

            .AddConditionalStrategy(
                ctx => Task.FromResult(ctx.Country == "EU"),
                new DelegateStrategyStep<AdvancedPaymentContext>(
                    "EURoute",
                    async ctx =>
                    {
                        ctx.ProcessingRoute = "EU_Compliant_Processor";
                        Console.WriteLine("Using EU compliant processor");
                        return StepResult.Success();
                    }))

            .DefaultStrategy = new DelegateStrategyStep<AdvancedPaymentContext>(
                "GlobalRoute",
                async ctx =>
                {
                    ctx.ProcessingRoute = "Global_Default_Processor";
                    Console.WriteLine("Using global default processor");
                    return StepResult.Success();
                });

        // 5. استفاده از Factory برای ایجاد استراتژی‌های شرطی
        var fraudCheckStrategy = ConditionalStrategyFactory.CreateConditional<AdvancedPaymentContext>(
            "FraudCheck",
            ctx => Task.FromResult(ctx.Amount > 5000 ||
                                  (ctx.Country == "HighRisk" && ctx.Amount > 1000)),
            async ctx =>
            {
                Console.WriteLine("Performing enhanced fraud check...");
                await Task.Delay(200);
                return StepResult.Success("Enhanced fraud check passed");
            });

        // 6. ایجاد Pipeline با Strategy Builder
        var builder = new StrategyBuilder<AdvancedPaymentContext>(null);

        var context = new AdvancedPaymentContext
        {
            Amount = 7500,
            Currency = "USD",
            Country = "US",
            CustomerType = "VIP",
            PaymentMethod = "CreditCard",
            CustomerTenureMonths = 18
        };

        var pipelineResult = await builder
            .AddStep(paymentMethodSelector)
            .AddStep(discountSelector)
            .AddStep(processingRouteSelector)
            .AddStep(fraudCheckStrategy)
            .AddStep("FinalCalculation", async ctx =>
            {
                var finalAmount = ctx.Amount - ctx.Discount + ctx.Fee;
                Console.WriteLine($"Final calculation: Amount={ctx.Amount}, Discount={ctx.Discount}, Fee={ctx.Fee}, Total={finalAmount}");
                return StepResult.Success();
            })
            .ExecuteAsync(context);

        Console.WriteLine();
        Console.WriteLine("=== Pipeline Execution Result ===");
        Console.WriteLine($"Success: {pipelineResult.IsSuccess}");

        if (!pipelineResult.IsSuccess)
        {
            Console.WriteLine("Errors:");
            foreach (var error in pipelineResult.Errors)
            {
                Console.WriteLine($"  ❌ {error}");
            }
        }
    }

    // مثال: استفاده از Property-Based Strategy Selector
    public static IStrategyStep<AdvancedPaymentContext> CreateCurrencyBasedStrategy()
    {
        return ConditionalStrategyFactory.CreatePropertyBased<AdvancedPaymentContext, string>(
            "CurrencyHandler",
            ctx => ctx.Currency,
            new Dictionary<string, Func<AdvancedPaymentContext, Task<StepResult>>>
            {
                ["USD"] = async ctx =>
                {
                    Console.WriteLine("Processing USD transaction");
                    // منطق خاص USD
                    return StepResult.Success();
                },
                ["EUR"] = async ctx =>
                {
                    Console.WriteLine("Processing EUR transaction");
                    // منطق خاص EUR
                    return StepResult.Success();
                },
                ["GBP"] = async ctx =>
                {
                    Console.WriteLine("Processing GBP transaction");
                    // منطق خاص GBP
                    return StepResult.Success();
                }
            },
            defaultHandler: async ctx =>
            {
                Console.WriteLine($"Processing {ctx.Currency} with default logic");
                return StepResult.Success();
            });
    }
}

// Context پیشرفته‌تر برای پرداخت
public class AdvancedPaymentContext : BaseContext
{
    public decimal Amount { get; set; }
    public string Currency { get; set; }
    public string Country { get; set; }
    public string CustomerType { get; set; } // "Regular", "Premium", "VIP"
    public string PaymentMethod { get; set; } // "CreditCard", "BankTransfer", "DigitalWallet"
    public bool IsRecurring { get; set; }
    public int CustomerTenureMonths { get; set; } // مدت زمان عضویت مشتری
    public decimal Discount { get; set; }
    public decimal Fee { get; set; }
    public string ProcessingRoute { get; set; }
}
