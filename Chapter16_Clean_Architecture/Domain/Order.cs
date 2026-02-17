// Chapter 16 — Clean Architecture: Domain Layer (zero dependencies)
namespace Chapter16.Domain;

public sealed class Order
{
    private readonly List<OrderItem> _items = new();
    private readonly List<IDomainEvent> _events = new();

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal Total => _items.Sum(i => i.Price * i.Qty);
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
    public IReadOnlyList<IDomainEvent> Events => _events.AsReadOnly();

    private Order() { }

    public static Order Create(Guid customerId, List<OrderItem> items)
    {
        if (items.Count == 0) throw new InvalidOperationException("Empty order");
        var o = new Order { Id = Guid.NewGuid(), CustomerId = customerId, Status = OrderStatus.Draft };
        o._items.AddRange(items);
        o._events.Add(new OrderCreatedEvent(o.Id, customerId, o.Total));
        return o;
    }

    public void Confirm()
    {
        if (Status != OrderStatus.Draft) throw new InvalidOperationException("Can only confirm draft");
        Status = OrderStatus.Confirmed;
        _events.Add(new OrderConfirmedEvent(Id));
    }

    public void Pay()
    {
        if (Status != OrderStatus.Confirmed) throw new InvalidOperationException("Must confirm first");
        Status = OrderStatus.Paid;
        _events.Add(new OrderPaidEvent(Id, Total));
    }

    public void ClearEvents() => _events.Clear();
}

public enum OrderStatus { Draft, Confirmed, Paid, Cancelled }
public record OrderItem(string Name, decimal Price, int Qty);
public interface IDomainEvent { DateTime OccurredAt { get; } }
public record OrderCreatedEvent(Guid OrderId, Guid CustomerId, decimal Total) : IDomainEvent
{ public DateTime OccurredAt => DateTime.UtcNow; }
public record OrderConfirmedEvent(Guid OrderId) : IDomainEvent
{ public DateTime OccurredAt => DateTime.UtcNow; }
public record OrderPaidEvent(Guid OrderId, decimal Total) : IDomainEvent
{ public DateTime OccurredAt => DateTime.UtcNow; }

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
    Task UpdateAsync(Order order, CancellationToken ct = default);
}
