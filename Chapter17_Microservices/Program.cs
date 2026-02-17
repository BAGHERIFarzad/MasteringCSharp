// Chapter 17 — Microservices: Service boundaries, API Gateway pattern
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("payments", c => c.BaseAddress = new Uri("http://localhost:5001"));
builder.Services.AddHttpClient("notifications", c => c.BaseAddress = new Uri("http://localhost:5002"));
builder.Services.AddScoped<IOrderFacade, OrderFacade>();
var app = builder.Build();

app.MapPost("/api/orders/{id}/pay", async (Guid id, IOrderFacade facade) =>
{
    var result = await facade.PayAsync(id);
    return result ? Results.Ok("Paid") : Results.BadRequest("Payment failed");
});
app.Run();

public interface IOrderFacade { Task<bool> PayAsync(Guid orderId); }

public class OrderFacade : IOrderFacade
{
    private readonly IHttpClientFactory _http;
    public OrderFacade(IHttpClientFactory http) => _http = http;
    public async Task<bool> PayAsync(Guid orderId)
    {
        var payments = _http.CreateClient("payments");
        var notifications = _http.CreateClient("notifications");
        var payResp = await payments.PostAsJsonAsync("/api/payments", new { OrderId = orderId });
        if (!payResp.IsSuccessStatusCode) return false;
        await notifications.PostAsJsonAsync("/api/notifications", new { OrderId = orderId, Event = "Paid" });
        return true;
    }
}
public partial class Program { }
