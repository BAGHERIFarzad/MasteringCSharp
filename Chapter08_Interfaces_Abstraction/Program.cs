// Chapter 08 — Interfaces, SOLID, Dependency Injection
Console.WriteLine("=== Chapter 08: Interfaces & Abstraction ===\n");

// DI composition root (manual without framework)
ILogger logger   = new ConsoleLogger();
IEmailService emailSvc = new SmtpEmailService(logger);
IOrderRepository repo  = new InMemoryOrderRepository();
var orderSvc = new OrderService(repo, emailSvc, logger);

var orderId = await orderSvc.CreateOrderAsync("alice@example.com", 99.99m);
Console.WriteLine($"Created order: {orderId}");

var order = await orderSvc.GetOrderAsync(orderId);
Console.WriteLine($"Order total: ${order?.Total}");

await orderSvc.ConfirmOrderAsync(orderId);
var confirmed = await orderSvc.GetOrderAsync(orderId);
Console.WriteLine($"Order status: {confirmed?.Status}");

// Notification strategy pattern (O in SOLID)
INotificationStrategy[] strategies =
[
    new EmailNotificationStrategy(emailSvc),
    new SmsNotificationStrategy(logger),
    new PushNotificationStrategy(logger)
];
var notifier = new NotificationService(strategies);
await notifier.NotifyAsync("user-1", "Order shipped!");

// ── Types ─────────────────────────────────────────────────
public interface ILogger { void Log(string message); }
public interface IEmailService { Task SendAsync(string to, string subject, string body); }
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id);
    Task AddAsync(Order order);
    Task UpdateAsync(Order order);
}
public interface INotificationStrategy
{
    Task NotifyAsync(string userId, string message);
}

public record Order(Guid Id, string Email, decimal Total)
{
    public string Status { get; set; } = "Draft";
}

public class ConsoleLogger : ILogger
{
    public void Log(string message) => Console.WriteLine($"[{DateTime.UtcNow:HH:mm:ss}] {message}");
}

public class SmtpEmailService : IEmailService
{
    private readonly ILogger _log;
    public SmtpEmailService(ILogger log) => _log = log;
    public Task SendAsync(string to, string subject, string body)
    {
        _log.Log($"EMAIL → {to}: {subject}");
        return Task.CompletedTask;
    }
}

public class InMemoryOrderRepository : IOrderRepository
{
    private readonly Dictionary<Guid, Order> _store = new();
    public Task<Order?> GetByIdAsync(Guid id) => Task.FromResult(_store.GetValueOrDefault(id));
    public Task AddAsync(Order o) { _store[o.Id] = o; return Task.CompletedTask; }
    public Task UpdateAsync(Order o) { _store[o.Id] = o; return Task.CompletedTask; }
}

public class OrderService
{
    private readonly IOrderRepository _repo;
    private readonly IEmailService _email;
    private readonly ILogger _log;
    public OrderService(IOrderRepository repo, IEmailService email, ILogger log)
    { _repo = repo; _email = email; _log = log; }

    public async Task<Guid> CreateOrderAsync(string email, decimal total)
    {
        var order = new Order(Guid.NewGuid(), email, total);
        await _repo.AddAsync(order);
        await _email.SendAsync(email, "Order Received", $"Total: ${total}");
        _log.Log($"Order created: {order.Id}");
        return order.Id;
    }
    public Task<Order?> GetOrderAsync(Guid id) => _repo.GetByIdAsync(id);
    public async Task ConfirmOrderAsync(Guid id)
    {
        var order = await _repo.GetByIdAsync(id);
        if (order is null) return;
        order.Status = "Confirmed";
        await _repo.UpdateAsync(order);
    }
}

public class EmailNotificationStrategy : INotificationStrategy
{
    private readonly IEmailService _email;
    public EmailNotificationStrategy(IEmailService e) => _email = e;
    public Task NotifyAsync(string userId, string message) =>
        _email.SendAsync($"{userId}@example.com", "Notification", message);
}
public class SmsNotificationStrategy : INotificationStrategy
{
    private readonly ILogger _log;
    public SmsNotificationStrategy(ILogger l) => _log = l;
    public Task NotifyAsync(string userId, string message)
    { _log.Log($"SMS → {userId}: {message}"); return Task.CompletedTask; }
}
public class PushNotificationStrategy : INotificationStrategy
{
    private readonly ILogger _log;
    public PushNotificationStrategy(ILogger l) => _log = l;
    public Task NotifyAsync(string userId, string message)
    { _log.Log($"PUSH → {userId}: {message}"); return Task.CompletedTask; }
}
public class NotificationService
{
    private readonly IEnumerable<INotificationStrategy> _strategies;
    public NotificationService(IEnumerable<INotificationStrategy> s) => _strategies = s;
    public async Task NotifyAsync(string userId, string message)
    {
        foreach (var s in _strategies)
            await s.NotifyAsync(userId, message);
    }
}
