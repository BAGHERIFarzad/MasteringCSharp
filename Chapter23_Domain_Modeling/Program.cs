// Chapter 23 — Demo Program
using Chapter23;

Console.WriteLine("=== Chapter 23: Domain Modeling ===\n");

var repo = new InMemoryOrderRepository();

// Create order
var items = new List<OrderItem>
{
    new("C# Book", new Money(39.99m, "USD"), 2),
    new("VS Code Pro", new Money(9.99m, "USD"), 1),
};
var order = Order.Create(Guid.NewGuid(), items);
await repo.AddAsync(order);

Console.WriteLine($"Created: {order.Id}  Status={order.Status}  Total={order.Total}");
Console.WriteLine($"Events: {string.Join(", ", order.DomainEvents.Select(e => e.GetType().Name))}");

// Confirm
order.Confirm();
await repo.UpdateAsync(order);
Console.WriteLine($"After Confirm: Status={order.Status}");

// Pay
order.Pay();
await repo.UpdateAsync(order);
Console.WriteLine($"After Pay: Status={order.Status}  PaidAt={order.PaidAt:HH:mm:ss}");

// Try to cancel paid order
try { order.Cancel("changed mind"); }
catch (InvalidOperationException ex) { Console.WriteLine($"Cancel failed (expected): {ex.Message}"); }

// Try to pay already-paid order
try { order.Pay(); }
catch (InvalidOperationException ex) { Console.WriteLine($"Double-pay failed (expected): {ex.Message}"); }

// Email value object
var email = Email.From("  ALICE@EXAMPLE.COM  ");
Console.WriteLine($"\nEmail normalized: {email}");
try { Email.From("notanemail"); }
catch (ArgumentException ex) { Console.WriteLine($"Bad email (expected): {ex.Message}"); }

Console.WriteLine("\nAll domain invariants enforced correctly!");
