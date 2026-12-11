namespace eCommerce.Infrastructure.Persistence.Entities;

public sealed class OrderSaga
{
    public Guid SagaId { get; set; }
    public required string Status { get; set; }
    public int UserId { get; set; }
    public required string ItemsJson { get; set; }
    public int? OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public decimal TotalAmount { get; set; }
    public string? PaymentReference { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    public List<OrderSagaLogEntry> LogEntries { get; set; } = [];
}

public sealed class OrderSagaLogEntry
{
    public long Id { get; set; }
    public Guid SagaId { get; set; }
    public DateTime AtUtc { get; set; }
    public required string Step { get; set; }
    public required string Outcome { get; set; }
    public string? Detail { get; set; }
}
