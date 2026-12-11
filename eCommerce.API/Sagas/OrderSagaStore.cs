using System.Text.Json;
using eCommerce.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace eCommerce.API.Sagas;

/// <summary>Saves saga state and history to the OrderSagas and OrderSagaLogEntries tables.</summary>
public sealed class OrderSagaStore(AppDbContext dbContext)
{
    public async Task SaveAsync(OrderSagaState saga)
    {
        var row = await dbContext.OrderSagas
            .Include(s => s.LogEntries)
            .FirstOrDefaultAsync(s => s.SagaId == saga.SagaId);

        if (row is null)
        {
            row = new OrderSaga
            {
                SagaId = saga.SagaId,
                UserId = saga.UserId,
                Status = saga.Status.ToString(),
                ItemsJson = JsonSerializer.Serialize(saga.Items),
                CreatedAtUtc = DateTime.UtcNow
            };
            dbContext.OrderSagas.Add(row);
        }

        row.Status = saga.Status.ToString();
        row.OrderId = saga.OrderId;
        row.OrderNumber = saga.OrderNumber;
        row.TotalAmount = saga.TotalAmount;
        row.PaymentReference = saga.PaymentReference;
        row.FailureReason = saga.FailureReason;
        row.UpdatedAtUtc = DateTime.UtcNow;

        // The log is append-only, so only the entries not stored yet are added.
        row.LogEntries.AddRange(saga.Log.Skip(row.LogEntries.Count).Select(e => new OrderSagaLogEntry
        {
            SagaId = saga.SagaId,
            AtUtc = e.AtUtc,
            Step = e.Step,
            Outcome = e.Outcome,
            Detail = e.Detail
        }));

        await dbContext.SaveChangesAsync();
    }

    public async Task<OrderSagaState?> FindAsync(Guid sagaId)
    {
        var row = await dbContext.OrderSagas
            .AsNoTracking()
            .Include(s => s.LogEntries.OrderBy(e => e.Id))
            .FirstOrDefaultAsync(s => s.SagaId == sagaId);

        if (row is null) return null;

        var saga = new OrderSagaState
        {
            SagaId = row.SagaId,
            UserId = row.UserId,
            Items = JsonSerializer.Deserialize<List<OrderSagaItem>>(row.ItemsJson)!,
            Status = Enum.Parse<SagaStatus>(row.Status),
            OrderId = row.OrderId,
            OrderNumber = row.OrderNumber,
            TotalAmount = row.TotalAmount,
            PaymentReference = row.PaymentReference,
            FailureReason = row.FailureReason
        };

        foreach (var e in row.LogEntries)
            saga.Log.Enqueue(new SagaLogEntry(e.AtUtc, e.Step, e.Outcome, e.Detail));

        return saga;
    }
}
