using eCommerce.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace eCommerce.API.Sagas.Steps;

/// <summary>Moves the order from Pending to Confirmed.</summary>
public sealed class ConfirmOrderStep(AppDbContext dbContext) : ISagaStep
{
    public string Name => "ConfirmOrder";

    public Task ExecuteAsync(OrderSagaState saga) => SetStatusAsync(saga, "Confirmed");

    public Task CompensateAsync(OrderSagaState saga) => SetStatusAsync(saga, "Pending");

    private Task SetStatusAsync(OrderSagaState saga, string status) =>
        dbContext.Orders
            .Where(o => o.Id == saga.OrderId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, status)
                .SetProperty(o => o.ModifiedBy, "saga")
                .SetProperty(o => o.ModifiedOn, DateTime.UtcNow));
}
