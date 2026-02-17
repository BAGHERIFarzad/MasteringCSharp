// Chapter 31 Capstone — API (composition root)
using Chapter31.Application;
using Chapter31.Contracts;
using Chapter31.Domain;
using Chapter31.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

var builder = WebApplication.CreateSlimBuilder(args);

// JSON with source gen (AOT-safe)
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.TypeInfoResolverChain.Insert(0, ContractsJsonContext.Default));

// Auth
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new()
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("super-secret-32-chars-key-here!!")),
        ValidateIssuer = false, ValidateAudience = false
    });
builder.Services.AddAuthorization();

// DI
builder.Services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();
builder.Services.AddSingleton<InMemoryOutboxWriter>();
builder.Services.AddSingleton<IOutboxWriter>(sp => sp.GetRequiredService<InMemoryOutboxWriter>());
builder.Services.AddSingleton<ICacheService, InMemoryCacheService>();
builder.Services.AddScoped<PayOrderHandler>();
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

// Endpoints
app.MapPost("/api/orders", async (CreateOrderRequest req, IOrderRepository repo) =>
{
    var items = req.Items.Select(i => new OrderItem(i.ProductName, i.Price, i.Quantity)).ToList();
    var order = Order.Create(req.UserId, items);
    await repo.AddAsync(order);
    var dto = new OrderDto(order.Id, order.UserId, order.Status.ToString(), order.Total, order.CreatedAt);
    return Results.Created($"/api/orders/{order.Id}", dto);
});

app.MapGet("/api/orders/{id:guid}", async (Guid id, IOrderRepository repo) =>
{
    var order = await repo.GetByIdAsync(id);
    if (order is null) return Results.NotFound();
    return Results.Ok(new OrderDto(order.Id, order.UserId, order.Status.ToString(), order.Total, order.CreatedAt));
});

app.MapPost("/api/orders/{id:guid}/pay", async (Guid id, ClaimsPrincipal user, PayOrderHandler handler) =>
{
    var userId = Guid.TryParse(user.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var uid)
        ? uid : Guid.NewGuid(); // fallback for demo
    var result = await handler.HandleAsync(new PayOrderCommand(id, userId));
    return result.IsSuccess ? Results.NoContent() : Results.BadRequest(new { result.Error });
}).RequireAuthorization();

app.Run();
public partial class Program { }
