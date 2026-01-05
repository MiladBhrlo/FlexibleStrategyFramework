using FlexibleStrategyFramework.Abstractions;
using PaymentProcessor.Contexts;

namespace PaymentProcessor.Strategies;

public class GatewayCommunicationStrategy : IStrategyStep<PaymentContext>
{
    private readonly IPaymentGateway _gateway;

    public GatewayCommunicationStrategy(IPaymentGateway gateway)
    {
        _gateway = gateway;
    }

    public string StrategyName => "Gateway Communication";
    public string StepName => "GatewayProcessing";
    public int Priority => 300;

    public async Task<StepResult> ExecuteAsync(PaymentContext context)
    {
        Console.WriteLine($"Processing payment {context.PaymentId} via gateway...");

        try
        {
            // Simulate gateway communication
            var response = await _gateway.ProcessPaymentAsync(
                context.Amount,
                context.Currency,
                context.CustomerEmail);

            context.GatewayResponse = new GatewayResponse
            {
                TransactionId = response.TransactionId,
                ResponseCode = response.ResponseCode,
                ResponseMessage = response.ResponseMessage,
                IsSuccess = response.IsSuccess,
                ResponseTime = DateTime.UtcNow
            };

            if (response.IsSuccess)
            {
                context.Status = PaymentStatus.Processing;
                return StepResult.Success($"Payment processed successfully. Transaction: {response.TransactionId}")
                    .WithOutputData("TransactionId", response.TransactionId)
                    .WithOutputData("GatewayResponse", response);
            }
            else
            {
                return StepResult.Failure($"Gateway declined payment: {response.ResponseMessage}")
                    .WithOutputData("GatewayResponse", response);
            }
        }
        catch (Exception ex)
        {
            return StepResult.Failure($"Gateway communication failed: {ex.Message}")
                .WithOutputData("Exception", ex);
        }
    }
}

// Mock payment gateway interface
public interface IPaymentGateway
{
    Task<GatewayProcessingResult> ProcessPaymentAsync(decimal amount, string currency, string customerEmail);
}

public class MockPaymentGateway : IPaymentGateway
{
    private readonly Random _random = new Random();

    public async Task<GatewayProcessingResult> ProcessPaymentAsync(decimal amount, string currency, string customerEmail)
    {
        await Task.Delay(200);

        // Simulate gateway response (90% success rate)
        var isSuccess = _random.Next(0, 10) > 0;

        return new GatewayProcessingResult
        {
            TransactionId = $"TXN{DateTime.Now:yyyyMMddHHmmssfff}",
            ResponseCode = isSuccess ? "00" : "05",
            ResponseMessage = isSuccess ? "Approved" : "Declined - Insufficient funds",
            IsSuccess = isSuccess
        };
    }
}

public class GatewayProcessingResult
{
    public string TransactionId { get; set; }
    public string ResponseCode { get; set; }
    public string ResponseMessage { get; set; }
    public bool IsSuccess { get; set; }
}