namespace eCommerce.API.Sagas.Steps;

/// <summary>Stands in for a call to an external payment provider.</summary>
public sealed class ProcessPaymentStep(ILogger<ProcessPaymentStep> logger) : ISagaStep
{
    public string Name => "ProcessPayment";

    public Task ExecuteAsync(OrderSagaState saga)
    {
        saga.PaymentReference = $"PAY-{Guid.NewGuid():N}";
        logger.LogInformation(
            "Simulated charge of {Amount} for OrderId {OrderId}, reference {PaymentReference}",
            saga.TotalAmount, saga.OrderId, saga.PaymentReference);
        return Task.CompletedTask;
    }

    public Task CompensateAsync(OrderSagaState saga)
    {
        logger.LogInformation(
            "Simulated refund of {Amount} for OrderId {OrderId}, reference {PaymentReference}",
            saga.TotalAmount, saga.OrderId, saga.PaymentReference);
        return Task.CompletedTask;
    }
}
