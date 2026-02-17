// Chapter 11 — Unit Testing (xUnit + Moq)
namespace Chapter11;

// Production code under test
public class OrderService
{
    private readonly IOrderRepository _repo;
    private readonly IEmailService _email;

    public OrderService(IOrderRepository repo, IEmailService email)
    { _repo = repo; _email = email; }

    public async Task<Order> CreateOrderAsync(string email, decimal total)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        if (total <= 0) throw new ArgumentException("Total must be positive");

        var order = new Order { Id = Guid.NewGuid(), Email = email, Total = total, Status = "Draft" };
        await _repo.AddAsync(order);
        await _email.SendAsync(email, "Order Received", $"Total: {total}");
        return order;
    }

    public async Task<Order?> GetOrderAsync(Guid id) => await _repo.GetByIdAsync(id);

    public async Task PayOrderAsync(Guid id)
    {
        var order = await _repo.GetByIdAsync(id) ?? throw new InvalidOperationException("Order not found");
        if (order.Status != "Draft") throw new InvalidOperationException($"Cannot pay order in {order.Status}");
        order.Status = "Paid";
        await _repo.UpdateAsync(order);
        await _email.SendAsync(order.Email, "Payment Confirmed", $"Order {id} paid");
    }
}

public class Order
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public decimal Total { get; set; }
    public string Status { get; set; } = "Draft";
}

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id);
    Task AddAsync(Order order);
    Task UpdateAsync(Order order);
}
public interface IEmailService
{
    Task SendAsync(string to, string subject, string body);
}
