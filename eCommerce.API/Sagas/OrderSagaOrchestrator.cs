using eCommerce.Infrastructure.Persistence.Entities;

namespace eCommerce.API.Sagas;

/// <summary>
/// Runs the steps in registration order. When one fails, compensates the completed
/// steps in reverse order. Each step commits in the same transaction as the saga state,
/// so the stored history always matches the data.
/// </summary>
public sealed class OrderSagaOrchestrator(
    IEnumerable<ISagaStep> steps,
    OrderSagaStore store,
    AppDbContext dbContext,
    ILogger<OrderSagaOrchestrator> logger)
{
    public async Task<OrderSagaState> RunAsync(OrderSagaState saga, SagaFailurePoint failAt)
    {
        await store.SaveAsync(saga);
        var completed = new Stack<ISagaStep>();

        foreach (var step in steps)
        {
            try
            {
                if (step.Name == failAt.ToString())
                    throw new InvalidOperationException($"Simulated failure at {step.Name}.");

                await RunInTransactionAsync(saga, step.Name, "Succeeded", () => step.ExecuteAsync(saga));

                completed.Push(step);
                logger.LogInformation("Saga {SagaId}: {Step} succeeded", saga.SagaId, step.Name);
            }
            catch (Exception exception)
            {
                saga.FailureReason = exception.Message;
                saga.Record(step.Name, "Failed", exception.Message);
                saga.Status = SagaStatus.Compensating;
                await store.SaveAsync(saga);
                logger.LogWarning(exception, "Saga {SagaId}: {Step} failed", saga.SagaId, step.Name);

                await CompensateAsync(saga, completed);
                return saga;
            }
        }

        saga.Status = SagaStatus.Completed;
        await store.SaveAsync(saga);
        return saga;
    }

    private async Task CompensateAsync(OrderSagaState saga, Stack<ISagaStep> completed)
    {
        var allCompensated = true;

        // Stack enumeration is last-in, first-out.
        foreach (var step in completed)
        {
            try
            {
                await RunInTransactionAsync(saga, step.Name, "Compensated", () => step.CompensateAsync(saga));
                logger.LogInformation("Saga {SagaId}: {Step} compensated", saga.SagaId, step.Name);
            }
            catch (Exception exception)
            {
                // Keep going so the remaining steps still get undone.
                allCompensated = false;
                saga.Record(step.Name, "CompensationFailed", exception.Message);
                await store.SaveAsync(saga);
                logger.LogError(exception, "Saga {SagaId}: {Step} compensation failed", saga.SagaId, step.Name);
            }
        }

        saga.Status = allCompensated ? SagaStatus.Compensated : SagaStatus.Failed;
        await store.SaveAsync(saga);
    }

    private async Task RunInTransactionAsync(OrderSagaState saga, string step, string outcome, Func<Task> action)
    {
        try
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync();
            await action();
            saga.Record(step, outcome);
            await store.SaveAsync(saga);
            await transaction.CommitAsync();
        }
        catch
        {
            // Drop whatever the rolled-back work left tracked, so a later save cannot write it.
            dbContext.ChangeTracker.Clear();
            throw;
        }
    }
}
