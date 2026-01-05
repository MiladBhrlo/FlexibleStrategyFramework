using FlexibleStrategyFramework.Core;

namespace PaymentProcessor.Contexts;

public class PaymentContext : BaseContext
{
    public string PaymentId { get; set; }
    public string InvoiceId { get; set; }
    public string TenantId { get; set; }
    public string GatewayId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public string CustomerEmail { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    // Gateway response if any
    public GatewayResponse GatewayResponse { get; set; }
}

public enum PaymentStatus
{
    Pending,
    Validated,
    FraudChecked,
    Processing,
    Completed,
    Failed,
    Refunded
}

public class GatewayResponse
{
    public string TransactionId { get; set; }
    public string ResponseCode { get; set; }
    public string ResponseMessage { get; set; }
    public bool IsSuccess { get; set; }
    public DateTime ResponseTime { get; set; }
}