using FlexibleStrategyFramework.Abstractions;
using Microsoft.Extensions.Logging;
using PaymentProcessor.Contexts;

namespace PaymentProcessor.UseCases;

public class ProcessPaymentUseCase
{
    private readonly IStrategyPipeline<PaymentContext> _pipeline;
    private readonly ILogger<ProcessPaymentUseCase> _logger;

    public ProcessPaymentUseCase(IStrategyPipeline<PaymentContext> pipeline,
                                 ILogger<ProcessPaymentUseCase> logger)
    {
        _pipeline = pipeline;
        _logger = logger;
    }

    public async Task<PaymentResult> ExecuteAsync(PaymentRequest request)
    {
        _logger.LogInformation("Starting payment processing for invoice {InvoiceId}", request.InvoiceId);

        var context = new PaymentContext
        {
            PaymentId = $"PAY-{Guid.NewGuid():N}",
            InvoiceId = request.InvoiceId,
            TenantId = request.TenantId,
            Amount = request.Amount,
            Currency = request.Currency,
            CustomerEmail = request.CustomerEmail,
            GatewayId = request.GatewayId
        };

        // Configure pipeline
        var config = new PipelineConfiguration
        {
            RequiredSteps = new List<string>
                {
                    "Validation",
                    "FraudCheck",
                    "GatewayProcessing",
                    "Notification"
                },
            StopOnFirstFailure = true,
            Timeout = TimeSpan.FromSeconds(30),
            EnableParallelExecution = false
        };

        // Execute pipeline
        var pipelineResult = await _pipeline.ExecuteAsync(context, config);

        // Map to business result
        var result = new PaymentResult
        {
            PaymentId = context.PaymentId,
            IsSuccess = pipelineResult.IsSuccess,
            Status = context.Status,
            TransactionId = context.GatewayResponse?.TransactionId,
            Errors = pipelineResult.Errors,
            Warnings = pipelineResult.Warnings,
            StepResults = pipelineResult.StepResults
        };

        _logger.LogInformation(
            "Payment processing completed. Success: {IsSuccess}, PaymentId: {PaymentId}",
            result.IsSuccess, result.PaymentId);

        return result;
    }
}

public class PaymentRequest
{
    public string InvoiceId { get; set; }
    public string TenantId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string CustomerEmail { get; set; }
    public string GatewayId { get; set; } = "MockGateway";
}

public class PaymentResult
{
    public string PaymentId { get; set; }
    public bool IsSuccess { get; set; }
    public PaymentStatus Status { get; set; }
    public string TransactionId { get; set; }
    public List<string> Errors { get; set; } = new List<string>();
    public List<string> Warnings { get; set; } = new List<string>();
    public Dictionary<string, StepResult> StepResults { get; set; } = new Dictionary<string, StepResult>();
}