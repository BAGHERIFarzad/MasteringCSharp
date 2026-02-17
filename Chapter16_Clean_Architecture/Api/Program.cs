// Chapter 16 — API Layer (composes everything)
using Chapter16.Application;
using Chapter16.Domain;
using Chapter16.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<IOrderRepository, InMemoryOrderRepository>();
builder.Services.AddScoped<PayOrderUseCase>();

var app = builder.Build();

app.MapPost("/api/orders/{id}/pay", async (Guid id, PayOrderUseCase uc) =>
{
    var result = await uc.HandleAsync(new PayOrderCommand(id, Guid.NewGuid()));
    return result.IsSuccess ? Results.NoContent() : Results.BadRequest(result.Error);
});

app.Run();
public partial class Program { }
