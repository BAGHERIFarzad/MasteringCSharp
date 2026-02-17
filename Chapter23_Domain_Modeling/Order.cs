// Chapter 23 — Domain Modeling: Aggregates, Value Objects, Domain Events
namespace Chapter23;

// ── Value Objects ──────────────────────────────────────────
public readonly record struct Money(decimal Amount, string Currency)
{
    public static Money Zero(string currency = "USD") => new(0, currency);
    public static Money operator +(Money a, Money b)
    {
        if (a.Currency != b.Currency) throw new InvalidOperationException("Currency mismatch");
        return new(a.Amount + b.Amount, a.Currency);
    }
    public static Money operator *(Money m, int qty) => new(m.Amount * qty, m.Currency);
    public static Money Sum(IEnumerable<Money> items)
    {
        var list = items.ToList();
        return list.Count == 0 ? Zero() : list.Aggregate((a, b) => a + b);
    }
    public override string ToString() => $"{Amount:F2} {Currency}";
}

public readonly record struct Email(string Value)
{
    public static Email From(string value)
    {
        if (!value.Contains('@')) throw new ArgumentException($"Invalid email: {value}");
        return new Email(value.ToLowerInvariant().Trim());
    }
    public override string ToString() => Value;
}

// ── Domain Events ──────────────────────────────────────────
public interface IDomainEvent { DateTime OccurredAt { get; } }
public sealed record OrderCreated(Guid OrderId, Guid CustomerId, Money Total, DateTime OccurredAt) : IDomainEvent;
public sealed record OrderConfirmed(Guid OrderId, DateTime OccurredAt) : IDomainEvent;
public sealed record OrderPaid(Guid OrderId, Money Total, DateTime OccurredAt) : IDomainEvent;
public sealed record OrderCancelled(Guid OrderId, string Reason, DateTime OccurredAt) : IDomainEvent;

// ── Entities ───────────────────────────────────────────────
public sealed class OrderItem
{
    public Guid Id { get; private set; }
    public string ProductName { get; private set; }
    public Money UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public Money LineTotal => UnitPrice * Quantity;

    public OrderItem(string productName, Money unitPrice, int qty)
    {
        if (qty <= 0) throw new ArgumentException("Quantity must be positive");
        Id = Guid.NewGuid();
        ProductName = productName;
        UnitPrice = unitPrice;
        Quantity = qty;
    }
}

// ── Order Aggregate Root ───────────────────────────────────
public sealed class Order
{
    private readonly List<OrderItem> _items = new();
    private readonly List<IDomainEvent> _events = new();

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public Money Total => Money.Sum(_items.Select(i => i.LineTotal));
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();
    public IReadOnlyList<IDomainEvent> DomainEvents => _events.AsReadOnly();
    public DateTime CreatedAt { get; private set; }
    public DateTime? PaidAt { get; private set; }

    private Order() { }

    public static Order Create(Guid customerId, List<OrderItem> items)
    {
        if (items.Count == 0) throw new InvalidOperationException("Order must have items");
        var order = new Order { Id = Guid.NewGuid(), CustomerId = customerId, Status = OrderStatus.Draft, CreatedAt = DateTime.UtcNow };
        order._items.AddRange(items);
        order._events.Add(new OrderCreated(order.Id, customerId, order.Total, DateTime.UtcNow));
        return order;
    }

    public void Confirm()
    {
        GuardAgainst(OrderStatus.Draft, "confirm");
        Status = OrderStatus.Confirmed;
        _events.Add(new OrderConfirmed(Id, DateTime.UtcNow));
    }

    public void Pay()
    {
        GuardAgainst(OrderStatus.Confirmed, "pay");
        Status = OrderStatus.Paid;
        PaidAt = DateTime.UtcNow;
        _events.Add(new OrderPaid(Id, Total, DateTime.UtcNow));
    }

    public void Cancel(string reason)
    {
        if (Status == OrderStatus.Paid) throw new InvalidOperationException("Cannot cancel paid order");
        Status = OrderStatus.Cancelled;
        _events.Add(new OrderCancelled(Id, reason, DateTime.UtcNow));
    }

    private void GuardAgainst(OrderStatus required, string action)
    {
        if (Status != required) throw new InvalidOperationException($"Cannot {action} order in '{Status}' state");
    }

    public void ClearEvents() => _events.Clear();
}

public enum OrderStatus { Draft, Confirmed, Paid, Cancelled }

// ── Repository Interface ───────────────────────────────────
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<Order>> GetByCustomerAsync(Guid customerId, CancellationToken ct = default);
    Task AddAsync(Order order, CancellationToken ct = default);
    Task UpdateAsync(Order order, CancellationToken ct = default);
}

// ── In-Memory Implementation ───────────────────────────────
public class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<Guid, Order> _store = new();
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_store.GetValueOrDefault(id));
    public Task<List<Order>> GetByCustomerAsync(Guid cid, CancellationToken ct = default) => Task.FromResult(_store.Values.Where(o => o.CustomerId == cid).ToList());
    public Task AddAsync(Order o, CancellationToken ct = default) { _store[o.Id] = o; return Task.CompletedTask; }
    public Task UpdateAsync(Order o, CancellationToken ct = default) { _store[o.Id] = o; return Task.CompletedTask; }
}
