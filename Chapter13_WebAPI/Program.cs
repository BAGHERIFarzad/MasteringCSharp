// Chapter 13 — ASP.NET Core Minimal APIs
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();

var app = builder.Build();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseHttpsRedirection();

// ── CRUD endpoints ─────────────────────────────────────────
app.MapGet("/api/products", async (IProductRepository repo) =>
    Results.Ok(await repo.GetAllAsync()))
    .WithName("GetProducts").WithTags("Products");

app.MapGet("/api/products/{id:guid}", async (Guid id, IProductRepository repo) =>
    await repo.GetByIdAsync(id) is { } p ? Results.Ok(p) : Results.NotFound())
    .WithName("GetProduct").WithTags("Products");

app.MapPost("/api/products", async (CreateProductRequest req, IProductRepository repo) =>
{
    if (string.IsNullOrWhiteSpace(req.Name)) return Results.BadRequest("Name required");
    if (req.Price <= 0) return Results.BadRequest("Price must be positive");
    var product = new Product(Guid.NewGuid(), req.Name, req.Price, req.Category);
    await repo.AddAsync(product);
    return Results.Created($"/api/products/{product.Id}", product);
}).WithName("CreateProduct").WithTags("Products");

app.MapPut("/api/products/{id:guid}", async (Guid id, UpdateProductRequest req, IProductRepository repo) =>
{
    var existing = await repo.GetByIdAsync(id);
    if (existing is null) return Results.NotFound();
    var updated = existing with { Name = req.Name ?? existing.Name, Price = req.Price ?? existing.Price };
    await repo.UpdateAsync(updated);
    return Results.Ok(updated);
}).WithName("UpdateProduct").WithTags("Products");

app.MapDelete("/api/products/{id:guid}", async (Guid id, IProductRepository repo) =>
{
    if (await repo.GetByIdAsync(id) is null) return Results.NotFound();
    await repo.DeleteAsync(id);
    return Results.NoContent();
}).WithName("DeleteProduct").WithTags("Products");

app.MapGet("/api/products/search", async (string? q, string? cat, IProductRepository repo) =>
{
    var all = await repo.GetAllAsync();
    if (!string.IsNullOrWhiteSpace(q))
        all = all.Where(p => p.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    if (!string.IsNullOrWhiteSpace(cat))
        all = all.Where(p => p.Category == cat).ToList();
    return Results.Ok(all);
}).WithName("SearchProducts").WithTags("Products");

app.Run();

// ── Types ──────────────────────────────────────────────────
public record Product(Guid Id, string Name, decimal Price, string Category);
public record CreateProductRequest(string Name, decimal Price, string Category);
public record UpdateProductRequest(string? Name, decimal? Price);

public interface IProductRepository
{
    Task<List<Product>> GetAllAsync();
    Task<Product?> GetByIdAsync(Guid id);
    Task AddAsync(Product p);
    Task UpdateAsync(Product p);
    Task DeleteAsync(Guid id);
}

public class InMemoryProductRepository : IProductRepository
{
    private readonly List<Product> _data =
    [
        new(Guid.NewGuid(), "C# Book", 39.99m, "Books"),
        new(Guid.NewGuid(), "VS Code", 0m, "Software"),
        new(Guid.NewGuid(), "Mechanical Keyboard", 149.99m, "Hardware")
    ];

    public Task<List<Product>> GetAllAsync() => Task.FromResult(_data.ToList());
    public Task<Product?> GetByIdAsync(Guid id) => Task.FromResult(_data.FirstOrDefault(p => p.Id == id));
    public Task AddAsync(Product p) { _data.Add(p); return Task.CompletedTask; }
    public Task UpdateAsync(Product p) { var i = _data.FindIndex(x => x.Id == p.Id); if (i >= 0) _data[i] = p; return Task.CompletedTask; }
    public Task DeleteAsync(Guid id) { _data.RemoveAll(p => p.Id == id); return Task.CompletedTask; }
}
public partial class Program { }
