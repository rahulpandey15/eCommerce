using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace eCommerce.API.Sagas;

/// <summary>Lets the demo force a failure at a chosen step.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SagaFailurePoint
{
    None,
    ReserveStock,
    ProcessPayment,
    ConfirmOrder
}

public sealed class OrderSagaRequest
{
    [Required, MinLength(1)]
    public List<OrderSagaItem> Items { get; set; } = [];

    public SagaFailurePoint FailAt { get; set; } = SagaFailurePoint.None;
}

public sealed class OrderSagaItem
{
    public int ProductId { get; set; }

    [Range(1, 1000)]
    public int Quantity { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SagaStatus
{
    Running,
    Completed,
    Compensating,
    Compensated,

    /// <summary>A compensation failed, so the data needs manual repair.</summary>
    Failed
}

public sealed record SagaLogEntry(DateTime AtUtc, string Step, string Outcome, string? Detail = null);

public sealed class OrderSagaState
{
    public Guid SagaId { get; init; } = Guid.NewGuid();
    public SagaStatus Status { get; set; } = SagaStatus.Running;
    public required int UserId { get; init; }
    public required IReadOnlyList<OrderSagaItem> Items { get; init; }
    public int? OrderId { get; set; }
    public string? OrderNumber { get; set; }
    public decimal TotalAmount { get; set; }
    public string? PaymentReference { get; set; }
    public string? FailureReason { get; set; }
    public ConcurrentQueue<SagaLogEntry> Log { get; } = new();

    public void Record(string step, string outcome, string? detail = null) =>
        Log.Enqueue(new SagaLogEntry(DateTime.UtcNow, step, outcome, detail));
}
