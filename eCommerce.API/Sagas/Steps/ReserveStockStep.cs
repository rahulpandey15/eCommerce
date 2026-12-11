using eCommerce.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace eCommerce.API.Sagas.Steps;

/// <summary>Takes the ordered quantities out of stock. Compensation puts them back.</summary>
public sealed class ReserveStockStep(AppDbContext dbContext) : ISagaStep
{
    public string Name => "ReserveStock";

    public async Task ExecuteAsync(OrderSagaState saga)
    {
        foreach (var item in saga.Items)
        {
            // The stock check and the decrement are one statement, so concurrent orders cannot oversell.
            var updated = await dbContext.Products
                .Where(p => p.Id == item.ProductId && p.StockQuantity >= item.Quantity)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity - item.Quantity));

            if (updated == 0)
                throw new InvalidOperationException($"Insufficient stock for product {item.ProductId}.");
        }
    }

    public async Task CompensateAsync(OrderSagaState saga)
    {
        foreach (var item in saga.Items)
        {
            await dbContext.Products
                .Where(p => p.Id == item.ProductId)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.StockQuantity, p => p.StockQuantity + item.Quantity));
        }
    }
}
