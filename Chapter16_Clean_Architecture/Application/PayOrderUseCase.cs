// Chapter 16 — Application Layer (depends only on Domain)
using Chapter16.Domain;
namespace Chapter16.Application;

public record PayOrderCommand(Guid OrderId, Guid UserId);

public class PayOrderUseCase
{
    private readonly IOrderRepository _repo;
    public PayOrderUseCase(IOrderRepository repo) => _repo = repo;

    public async Task<Result> HandleAsync(PayOrderCommand cmd, CancellationToken ct = default)
    {
        var order = await _repo.GetByIdAsync(cmd.OrderId, ct);
        if (order is null) return Result.Fail("Order not found");
        if (order.CustomerId != cmd.UserId) return Result.Fail("Forbidden");
        try { order.Pay(); }
        catch (InvalidOperationException ex) { return Result.Fail(ex.Message); }
        await _repo.UpdateAsync(order, ct);
        order.ClearEvents();
        return Result.Ok();
    }
}

public record Result(bool IsSuccess, string? Error)
{
    public static Result Ok() => new(true, null);
    public static Result Fail(string error) => new(false, error);
}
