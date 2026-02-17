// Chapter 22 — Caching: IMemoryCache, IDistributedCache, Cache-Aside
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddMemoryCache();
builder.Services.AddDistributedMemoryCache(); // in-prod: AddStackExchangeRedisCache
builder.Services.AddScoped<ProductCacheService>();
var app = builder.Build();

// Memory cache
app.MapGet("/api/products/{id}", async (int id, ProductCacheService svc) =>
{
    var product = await svc.GetProductAsync(id);
    return product is not null ? Results.Ok(product) : Results.NotFound();
});

// Distributed cache
app.MapGet("/api/config/{key}", async (string key, IDistributedCache cache) =>
{
    var json = await cache.GetStringAsync(key);
    if (json is not null) return Results.Ok(new { Source = "cache", Value = json });
    var value = $"config-value-for-{key}";
    await cache.SetStringAsync(key, value, new DistributedCacheEntryOptions
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10),
        SlidingExpiration = TimeSpan.FromMinutes(2)
    });
    return Results.Ok(new { Source = "computed", Value = value });
});

app.Run();

public class Product { public int Id { get; set; } public string Name { get; set; } = ""; public decimal Price { get; set; } }

public class ProductCacheService
{
    private readonly IMemoryCache _cache;
    private static int _dbCallCount = 0;

    public ProductCacheService(IMemoryCache cache) => _cache = cache;

    public async Task<Product?> GetProductAsync(int id)
    {
        var cacheKey = $"product:{id}";
        if (_cache.TryGetValue(cacheKey, out Product? cached))
        {
            Console.WriteLine($"Cache HIT for product:{id}");
            return cached;
        }

        Console.WriteLine($"Cache MISS for product:{id} — fetching from DB (call #{++_dbCallCount})");
        var product = await GetFromDbAsync(id);

        if (product is not null)
        {
            var opts = new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(5))
                .SetSlidingExpiration(TimeSpan.FromMinutes(1))
                .SetPriority(CacheItemPriority.Normal);
            _cache.Set(cacheKey, product, opts);
        }
        return product;
    }

    public void Invalidate(int id) => _cache.Remove($"product:{id}");

    private static Task<Product?> GetFromDbAsync(int id) =>
        Task.FromResult<Product?>(id <= 3 ? new Product { Id = id, Name = $"Product-{id}", Price = id * 9.99m } : null);
}
public partial class Program { }
