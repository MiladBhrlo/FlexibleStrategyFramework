using FlexibleStrategyFramework.Abstractions;
using PaymentProcessor.Contexts;

namespace PaymentProcessor.Strategies;

public class PaymentValidationStrategy : IStrategyStep<PaymentContext>
{
    public string StrategyName => "Payment Validation";
    public string StepName => "Validation";
    public int Priority => 100;

    public async Task<StepResult> ExecuteAsync(PaymentContext context)
    {
        Console.WriteLine($"Validating payment {context.PaymentId}...");

        // Simulate validation logic
        await Task.Delay(100);

        if (context.Amount <= 0)
            return StepResult.Failure("Payment amount must be greater than zero");

        if (string.IsNullOrEmpty(context.CustomerEmail))
            return StepResult.Failure("Customer email is required");

        if (!IsValidEmail(context.CustomerEmail))
            return StepResult.Failure("Invalid email format");

        if (context.Amount > 10000)
        {
            return StepResult.Success("Payment validated with warning (large amount)")
                .WithOutputData("RequiresManualReview", true)
                .WithOutputData("ReviewReason", "Large amount");
        }

        context.Status = PaymentStatus.Validated;
        return StepResult.Success("Payment validated successfully");
    }

    private bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }
}

// Extension method for easier StepResult creation
public static class StepResultExtensions
{
    public static StepResult WithOutputData(this StepResult stepResult, string key, object value)
    {
        stepResult.OutputData[key] = value;
        return stepResult;
    }
}