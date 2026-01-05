using FlexibleStrategyFramework.Abstractions;
using PaymentProcessor.Contexts;

namespace PaymentProcessor.Strategies;

public class FraudDetectionStrategy : IStrategyStep<PaymentContext>
{
    public string StrategyName => "Fraud Detection";
    public string StepName => "FraudCheck";
    public int Priority => 200;

    public async Task<StepResult> ExecuteAsync(PaymentContext context)
    {
        Console.WriteLine($"Checking fraud for payment {context.PaymentId}...");

        await Task.Delay(150);

        // Simulate fraud detection logic
        var isHighRisk = context.Amount > 5000 &&
                       (context.CustomerEmail?.Contains("test") == true ||
                        context.CustomerEmail?.Contains("temp") == true);

        if (isHighRisk)
        {
            return StepResult.Failure("Potential fraud detected", shouldContinue: false)
                .WithOutputData("RiskLevel", "High")
                .WithOutputData("RiskReason", "Suspicious email pattern with large amount");
        }

        // Check for velocity (multiple payments in short time)
        var velocityRisk = CheckPaymentVelocity(context);
        if (velocityRisk)
        {
            return StepResult.Success("Velocity check passed with warning")
                .WithOutputData("RiskLevel", "Medium")
                .WithOutputData("RequiresAdditionalVerification", true);
        }

        context.Status = PaymentStatus.FraudChecked;
        return StepResult.Success("Fraud check passed");
    }

    private bool CheckPaymentVelocity(PaymentContext context)
    {
        // Simulated logic
        return context.Amount > 1000 && DateTime.Now.Hour >= 22;
    }
}