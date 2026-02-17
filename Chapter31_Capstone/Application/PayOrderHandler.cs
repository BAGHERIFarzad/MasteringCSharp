// Chapter 31 Capstone — Application Layer
using Chapter31.Domain;
using Chapter31.Contracts;
namespace Chapter31.Application;

public record PayOrderCommand(Guid OrderId, Guid UserId);
public record PayOrderResult(bool IsSuccess, string? Error = null);

public interface IOutboxWriter { Task WriteAsync<T>(T evt, CancellationToken ct = default) where T : class; }
public interface ICacheService { Task RemoveAsync(string key); }

public class PayOrderHandler
{
    private readonly IOrderRepository _orders;
    private readonly IOutboxWriter _outbox;
    private readonly ICacheService _cache;

    public PayOrderHandler(IOrderRepository orders, IOutboxWriter outbox, ICacheService cache)
    { _orders = orders; _outbox = outbox; _cache = cache; }

    public async Task<PayOrderResult> HandleAsync(PayOrderCommand cmd, CancellationToken ct = default)
    {
        var order = await _orders.GetByIdAsync(cmd.OrderId, ct);
        if (order is null) return new(false, "Order not found");
        if (order.UserId != cmd.UserId) return new(false, "Forbidden");

        try { order.Pay(); }
        catch (InvalidOperationException ex) { return new(false, ex.Message); }

        await _orders.UpdateAsync(order, ct);

        // Write integration event to outbox (same logical transaction)
        foreach (var evt in order.DomainEvents.OfType<OrderPaid>())
        {
            await _outbox.WriteAsync(new OrderPaidV1(
                evt.OrderId, order.UserId, evt.Total, evt.Currency, evt.OccurredAt), ct);
        }
        order.ClearEvents();

        await _cache.RemoveAsync($"order:{cmd.OrderId}");
        return new(true);
    }
}
