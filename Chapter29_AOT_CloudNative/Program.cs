// Chapter 29 — NativeAOT, Trimming, JSON Source Generation, Cloud-Native
using System.Text.Json.Serialization;

var builder = WebApplication.CreateSlimBuilder(args);  // AOT-optimized builder

// Configure JSON with source generation (required for AOT)
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, ApiJsonContext.Default);
});

builder.Services.AddHealthChecks()
    .AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy());

var app = builder.Build();

// Health probes (Kubernetes)
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

// AOT-safe endpoints using typed DTOs (NOT anonymous objects!)
app.MapGet("/api/orders", () =>
{
    var orders = new List<OrderDto>
    {
        new(Guid.NewGuid(), "alice@example.com", 99.99m, "Paid"),
        new(Guid.NewGuid(), "bob@example.com",   49.99m, "Draft")
    };
    return Results.Ok(orders);  // AOT-safe: OrderDto registered in JsonContext
});

app.MapPost("/api/orders", (CreateOrderRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.CustomerEmail))
        return Results.BadRequest(new ErrorResponse("Email required"));
    var order = new OrderDto(Guid.NewGuid(), req.CustomerEmail, req.Total, "Draft");
    return Results.Created($"/api/orders/{order.Id}", order);
});

app.MapGet("/api/info", () => Results.Ok(new AppInfo(
    "OrderApi", "1.0.0",
    Environment.Version.ToString(),
    DateTime.UtcNow)));

app.Run();

// ── DTOs (required for AOT — no anonymous types!) ─────────
public record OrderDto(Guid Id, string CustomerEmail, decimal Total, string Status);
public record CreateOrderRequest(string CustomerEmail, decimal Total);
public record ErrorResponse(string Message);
public record AppInfo(string Name, string Version, string DotNetVersion, DateTime StartedAt);

// ── JSON Source Generation Context (AOT-safe) ─────────────
[JsonSerializable(typeof(OrderDto))]
[JsonSerializable(typeof(List<OrderDto>))]
[JsonSerializable(typeof(CreateOrderRequest))]
[JsonSerializable(typeof(ErrorResponse))]
[JsonSerializable(typeof(AppInfo))]
public partial class ApiJsonContext : JsonSerializerContext { }

public partial class Program { }
