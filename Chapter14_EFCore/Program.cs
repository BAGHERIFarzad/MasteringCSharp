// Chapter 14 — Entity Framework Core
// Using SQLite (no external server needed)
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite("Data Source=chapter14.db"));
var app = builder.Build();

// Auto-migrate
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    if (!await db.Products.AnyAsync())
    {
        db.Products.AddRange(
            new Product { Name = "Widget A", Price = 9.99m, Stock = 100 },
            new Product { Name = "Widget B", Price = 19.99m, Stock = 50 },
            new Product { Name = "Gadget X", Price = 49.99m, Stock = 25 }
        );
        await db.SaveChangesAsync();
    }
}

app.MapGet("/products", (AppDbContext db) => db.Products.AsNoTracking().ToListAsync());
app.MapGet("/products/{id}", async (int id, AppDbContext db) =>
    await db.Products.FindAsync(id) is { } p ? Results.Ok(p) : Results.NotFound());

app.MapPost("/products", async (CreateReq req, AppDbContext db) =>
{
    var p = new Product { Name = req.Name, Price = req.Price, Stock = req.Stock };
    db.Products.Add(p);
    await db.SaveChangesAsync();
    return Results.Created($"/products/{p.Id}", p);
});

app.MapPut("/products/{id}", async (int id, CreateReq req, AppDbContext db) =>
{
    var p = await db.Products.FindAsync(id);
    if (p is null) return Results.NotFound();
    p.Name = req.Name; p.Price = req.Price; p.Stock = req.Stock;
    await db.SaveChangesAsync();
    return Results.Ok(p);
});

app.MapDelete("/products/{id}", async (int id, AppDbContext db) =>
{
    var p = await db.Products.FindAsync(id);
    if (p is null) return Results.NotFound();
    db.Products.Remove(p);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

// Precompiled query (AOT-friendly)
app.MapGet("/products/cheap", (AppDbContext db) =>
    CheapProducts(db).ToListAsync());

app.Run();

static readonly Func<AppDbContext, IAsyncEnumerable<Product>> CheapProducts =
    EF.CompileAsyncQuery((AppDbContext db) =>
        db.Products.Where(p => p.Price < 15m).OrderBy(p => p.Price));

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public record CreateReq(string Name, decimal Price, int Stock);

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> o) : base(o) { }
    public DbSet<Product> Products => Set<Product>();
    protected override void OnModelCreating(ModelBuilder m)
        => m.Entity<Product>().Property(p => p.Price).HasPrecision(18, 2);
}
public partial class Program { }
