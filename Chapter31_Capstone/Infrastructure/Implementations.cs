// Chapter 31 Capstone — Infrastructure (EF Core / Redis / Outbox stubs)
using Chapter31.Domain;
using Chapter31.Application;
using System.Text.Json;
namespace Chapter31.Infrastructure;

public class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<Guid, Order> _store = new();
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_store.GetValueOrDefault(id));
    public Task AddAsync(Order o, CancellationToken ct = default) { _store[o.Id] = o; return Task.CompletedTask; }
    public Task UpdateAsync(Order o, CancellationToken ct = default) { _store[o.Id] = o; return Task.CompletedTask; }
}

public class InMemoryOutboxWriter : IOutboxWriter
{
    private readonly List<(string Type, string Payload)> _messages = new();
    public Task WriteAsync<T>(T evt, CancellationToken ct = default) where T : class
    {
        _messages.Add((typeof(T).Name, JsonSerializer.Serialize(evt)));
        Console.WriteLine($"[OUTBOX] Queued: {typeof(T).Name}");
        return Task.CompletedTask;
    }
    public IReadOnlyList<(string Type, string Payload)> GetAll() => _messages;
}

public class InMemoryCacheService : ICacheService
{
    private readonly Dictionary<string, object> _cache = new();
    public Task RemoveAsync(string key) { _cache.Remove(key); Console.WriteLine($"[CACHE] Invalidated: {key}"); return Task.CompletedTask; }
}
