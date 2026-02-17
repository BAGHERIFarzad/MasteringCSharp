// Chapter 16 — Infrastructure Layer (EF Core, Redis, etc.)
using Chapter16.Domain;
namespace Chapter16.Infrastructure;

public class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<Guid, Order> _store = new();
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_store.GetValueOrDefault(id));
    public Task AddAsync(Order o, CancellationToken ct = default) { _store[o.Id] = o; return Task.CompletedTask; }
    public Task UpdateAsync(Order o, CancellationToken ct = default) { _store[o.Id] = o; return Task.CompletedTask; }
}
