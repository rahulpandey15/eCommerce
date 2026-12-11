namespace eCommerce.API.Sagas;

/// <summary>
/// One local transaction in the saga, paired with the action that undoes it.
/// The orchestrator runs both methods inside a database transaction, so steps must not open
/// their own. A step that throws is rolled back and not compensated.
/// </summary>
public interface ISagaStep
{
    string Name { get; }

    Task ExecuteAsync(OrderSagaState saga);

    Task CompensateAsync(OrderSagaState saga);
}
