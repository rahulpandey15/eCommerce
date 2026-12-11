using eCommerce.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace eCommerce.API.Sagas.Steps;

/// <summary>Inserts a Pending order. Compensation marks it Cancelled and keeps the row.</summary>
public sealed class CreateOrderStep(AppDbContext dbContext) : ISagaStep
{
    public string Name => "CreateOrder";

    public async Task ExecuteAsync(OrderSagaState saga)
    {
        var productIds = saga.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await dbContext.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id) && p.IsActive)
            .ToDictionaryAsync(p => p.Id);

        var missing = productIds.Where(id => !products.ContainsKey(id)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"Unknown or inactive product id(s): {string.Join(", ", missing)}.");

        var now = DateTime.UtcNow;
        var items = saga.Items.Select(i => new OrderItem
        {
            ProductId = i.ProductId,
            ProductName = products[i.ProductId].Name,
            Quantity = i.Quantity,
            UnitPrice = products[i.ProductId].Price,
            TotalPrice = products[i.ProductId].Price * i.Quantity,
            CreatedBy = "saga",
            CreatedOn = now
        }).ToList();

        var order = new Order
        {
            OrderNumber = $"ORD-{now.Ticks}",
            Status = "Pending",
            UserId = saga.UserId,
            TotalAmount = items.Sum(i => i.TotalPrice),
            OrderItems = items,
            CreatedBy = "saga",
            CreatedOn = now
        };

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();

        saga.OrderId = order.Id;
        saga.OrderNumber = order.OrderNumber;
        saga.TotalAmount = order.TotalAmount;
    }

    public Task CompensateAsync(OrderSagaState saga) =>
        dbContext.Orders
            .Where(o => o.Id == saga.OrderId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, "Cancelled")
                .SetProperty(o => o.ModifiedBy, "saga")
                .SetProperty(o => o.ModifiedOn, DateTime.UtcNow));
}
