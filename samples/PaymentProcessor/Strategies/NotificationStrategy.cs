using FlexibleStrategyFramework.Abstractions;
using PaymentProcessor.Contexts;

namespace PaymentProcessor.Strategies;

public class NotificationStrategy : IStrategyStep<PaymentContext>
{
    public string StrategyName => "Notification";
    public string StepName => "Notification";
    public int Priority => 400;

    public async Task<StepResult> ExecuteAsync(PaymentContext context)
    {
        Console.WriteLine($"Sending notifications for payment {context.PaymentId}...");

        await Task.Delay(50);

        // Determine notification type based on payment status
        if (context.Status == PaymentStatus.Processing ||
            context.Status == PaymentStatus.Completed)
        {
            Console.WriteLine($"✅ Sent success notification to {context.CustomerEmail}");
            return StepResult.Success("Success notification sent");
        }
        else if (context.Status == PaymentStatus.Failed)
        {
            Console.WriteLine($"❌ Sent failure notification to {context.CustomerEmail}");
            return StepResult.Success("Failure notification sent");
        }

        return StepResult.Success("No notification required");
    }
}