using System.Text.Json;
namespace Chapter24;

// ── Outbox Publisher (same transaction as domain changes) ──
public interface IOutboxWriter
{
    Task WriteAsync<T>(T evt, CancellationToken ct = default) where T : class;
}

public class InMemoryOutboxWriter : IOutboxWriter
{
    private readonly InMemoryOutboxStore _store;
    public InMemoryOutboxWriter(InMemoryOutboxStore store) => _store = store;
    public Task WriteAsync<T>(T evt, CancellationToken ct = default) where T : class
    {
        _store.Add(new OutboxMessage
        {
            Type = typeof(T).Name,
            Payload = JsonSerializer.Serialize(evt)
        });
        return Task.CompletedTask;
    }
}

// ── In-memory store (replace with DbContext in prod) ───────
public class InMemoryOutboxStore
{
    private readonly List<OutboxMessage> _messages = new();
    public void Add(OutboxMessage m) => _messages.Add(m);
    public List<OutboxMessage> GetPending() => _messages.Where(m => !m.IsProcessed && m.RetryCount < 3).Take(10).ToList();
    public List<OutboxMessage> GetAll() => _messages.ToList();
}

public class InMemoryInboxStore
{
    private readonly HashSet<Guid> _processed = new();
    public bool IsAlreadyProcessed(Guid messageId) => _processed.Contains(messageId);
    public void MarkProcessed(Guid messageId) => _processed.Add(messageId);
}

// ── Outbox Publisher Background Worker ────────────────────
public class OutboxWorker
{
    private readonly InMemoryOutboxStore _outbox;
    private readonly IEventBus _bus;
    private readonly ILogger<OutboxWorker> _logger;

    public OutboxWorker(InMemoryOutboxStore outbox, IEventBus bus, ILogger<OutboxWorker> logger)
    { _outbox = outbox; _bus = bus; _logger = logger; }

    public async Task ProcessAsync(CancellationToken ct = default)
    {
        var pending = _outbox.GetPending();
        _logger.LogInformation("Processing {Count} outbox messages", pending.Count);
        foreach (var msg in pending)
        {
            try
            {
                await _bus.PublishAsync(msg.Type, msg.Payload, ct);
                msg.ProcessedAt = DateTime.UtcNow;
                _logger.LogInformation("Published: {Type} [{Id}]", msg.Type, msg.Id);
            }
            catch (Exception ex)
            {
                msg.RetryCount++;
                msg.Error = ex.Message;
                _logger.LogError(ex, "Failed to publish {Type}", msg.Type);
            }
        }
    }
}

// ── Event Bus Interface ────────────────────────────────────
public interface IEventBus
{
    Task PublishAsync(string type, string payload, CancellationToken ct = default);
    Task SubscribeAsync<T>(Func<T, Task> handler) where T : class;
}

public class InMemoryEventBus : IEventBus
{
    private readonly Dictionary<string, List<Func<string, Task>>> _handlers = new();

    public async Task PublishAsync(string type, string payload, CancellationToken ct = default)
    {
        Console.WriteLine($"[BUS] Publishing {type}");
        if (_handlers.TryGetValue(type, out var handlers))
            foreach (var h in handlers) await h(payload);
    }

    public Task SubscribeAsync<T>(Func<T, Task> handler) where T : class
    {
        var type = typeof(T).Name;
        if (!_handlers.ContainsKey(type)) _handlers[type] = new();
        _handlers[type].Add(async payload =>
        {
            var evt = JsonSerializer.Deserialize<T>(payload)!;
            await handler(evt);
        });
        return Task.CompletedTask;
    }
}

// ── Inbox Handler (idempotent) ─────────────────────────────
public class InboxHandler
{
    private readonly InMemoryInboxStore _inbox;

    public InboxHandler(InMemoryInboxStore inbox) => _inbox = inbox;

    public async Task HandleAsync<T>(Guid messageId, T evt, Func<T, Task> process)
    {
        if (_inbox.IsAlreadyProcessed(messageId))
        {
            Console.WriteLine($"[INBOX] Duplicate detected, skipping {messageId}");
            return;
        }
        await process(evt);
        _inbox.MarkProcessed(messageId);
        Console.WriteLine($"[INBOX] Processed {messageId}");
    }
}
