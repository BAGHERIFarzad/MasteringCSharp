// Chapter 31 Capstone — Domain Layer (zero dependencies)
namespace Chapter31.Domain;

public interface IDomainEvent { DateTime OccurredAt { get; } }
public sealed record OrderCreated(Guid OrderId, Guid UserId, decimal Total, DateTime OccurredAt) : IDomainEvent;
public sealed record OrderPaid(Guid OrderId, decimal Total, string Currency, DateTime OccurredAt) : IDomainEvent;

public sealed class Order
{
    private readonly List<OrderItem> _items = new();
    private readonly List<IDomainEvent> _events = new();

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public OrderStatus Status { get; private set; }
    public decimal Total => _items.Sum(i => i.Price * i.Quantity);
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
    public IReadOnlyList<IDomainEvent> DomainEvents => _events.AsReadOnly();
    public DateTime CreatedAt { get; private set; }
    public DateTime? PaidAt { get; private set; }

    private Order() { }

    public static Order Create(Guid userId, List<OrderItem> items)
    {
        if (items.Count == 0) throw new InvalidOperationException("Order must have items");
        var o = new Order { Id = Guid.NewGuid(), UserId = userId, Status = OrderStatus.Draft, CreatedAt = DateTime.UtcNow };
        o._items.AddRange(items);
        o._events.Add(new OrderCreated(o.Id, userId, o.Total, DateTime.UtcNow));
        return o;
    }

    public void Confirm()
    {
        if (Status != OrderStatus.Draft) throw new InvalidOperationException("Only draft orders can be confirmed");
        Status = OrderStatus.Confirmed;
    }

    public void Pay()
    {
        if (Status != OrderStatus.Confirmed) throw new InvalidOperationException("Only confirmed orders can be paid");
        Status = OrderStatus.Paid;
        PaidAt = DateTime.UtcNow;
        _events.Add(new OrderPaid(Id, Total, "USD", DateTime.UtcNow));
    }

    public void ClearEvents() => _events.Clear();
}

public enum OrderStatus { Draft, Confirmed, Paid, Cancelled }
public record OrderItem(string ProductName, decimal Price, int Quantity);
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
    Task UpdateAsync(Order order, CancellationToken ct = default);
}
