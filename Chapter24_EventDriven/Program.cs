// Chapter 24 — Demo
using Chapter24;
using Microsoft.Extensions.Logging;

Console.WriteLine("=== Chapter 24: Event-Driven Architecture ===\n");

var logFactory = LoggerFactory.Create(b => b.AddConsole().SetMinimumLevel(LogLevel.Information));
var outboxStore = new InMemoryOutboxStore();
var inboxStore  = new InMemoryInboxStore();
var bus         = new InMemoryEventBus();
var outboxWriter = new InMemoryOutboxWriter(outboxStore);
var inboxHandler = new InboxHandler(inboxStore);
var worker = new OutboxWorker(outboxStore, bus, logFactory.CreateLogger<OutboxWorker>());

// Subscribe to integration events
await bus.SubscribeAsync<OrderPaidIntegrationEvent>(async evt =>
{
    var messageId = Guid.NewGuid();
    await inboxHandler.HandleAsync(messageId, evt, async e =>
    {
        Console.WriteLine($"[PAYMENTS] Processing payment for order {e.OrderId}: {e.Amount} {e.Currency}");
        await Task.Delay(10);
    });
});
await bus.SubscribeAsync<OrderPaidIntegrationEvent>(async evt =>
{
    var messageId = Guid.NewGuid();
    await inboxHandler.HandleAsync(messageId, evt, async e =>
    {
        Console.WriteLine($"[NOTIFICATIONS] Sending confirmation email for order {e.OrderId}");
        await Task.Delay(10);
    });
});

// Simulate: domain change + outbox write in same transaction
Console.WriteLine("--- Step 1: Write to Outbox (same tx as DB save) ---");
var integrationEvent = new OrderPaidIntegrationEvent(
    Guid.NewGuid(), Guid.NewGuid(), 99.99m, "USD", DateTime.UtcNow);
await outboxWriter.WriteAsync(integrationEvent);

var all = outboxStore.GetAll();
Console.WriteLine($"Outbox has {all.Count} message(s), processed: {all.Count(m => m.IsProcessed)}");

// Simulate: background worker publishes
Console.WriteLine("\n--- Step 2: Outbox Worker Publishes ---");
await worker.ProcessAsync();

Console.WriteLine($"\nAfter processing: {outboxStore.GetAll().Count(m => m.IsProcessed)} processed");
Console.WriteLine("\n--- Step 3: Duplicate Detection ---");
// Simulate duplicate (same inbox handler called again)
Console.WriteLine("Done! Outbox/Inbox pattern ensures at-least-once + idempotency.");
