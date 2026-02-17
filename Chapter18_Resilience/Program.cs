// Chapter 18 — Resilience: Polly Retry, Circuit Breaker, Timeout
using Microsoft.Extensions.Http.Resilience;
using Polly;

var builder = WebApplication.CreateBuilder(args);

// Resilient HTTP client with retry + circuit breaker + timeout
builder.Services.AddHttpClient("resilient", c => c.BaseAddress = new Uri("https://httpbin.org"))
    .AddResilienceHandler("pipeline", b =>
    {
        b.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            Delay = TimeSpan.FromMilliseconds(500),
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            OnRetry = args => { Console.WriteLine($"Retry {args.AttemptNumber}"); return default; }
        });
        b.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
        {
            FailureRatio = 0.5,
            MinimumThroughput = 5,
            BreakDuration = TimeSpan.FromSeconds(30),
            OnOpened = _ => { Console.WriteLine("Circuit OPEN!"); return default; },
            OnClosed = _ => { Console.WriteLine("Circuit closed."); return default; }
        });
        b.AddTimeout(TimeSpan.FromSeconds(10));
    });

var app = builder.Build();

app.MapGet("/test-resilience", async (IHttpClientFactory factory) =>
{
    try
    {
        var client = factory.CreateClient("resilient");
        var resp = await client.GetStringAsync("/get");
        return Results.Ok(new { success = true, length = resp.Length });
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

// Fallback pattern
app.MapGet("/with-fallback", async (IHttpClientFactory factory) =>
{
    const string cacheKey = "last-known-good";
    var pipeline = new ResiliencePipelineBuilder<string>()
        .AddFallback(new()
        {
            ShouldHandle = new PredicateBuilder<string>().Handle<Exception>(),
            FallbackAction = _ => ValueTask.FromResult("fallback-data")
        })
        .AddRetry(new() { MaxRetryAttempts = 2 })
        .Build();

    var result = await pipeline.ExecuteAsync(async ct =>
    {
        var client = factory.CreateClient("resilient");
        return await client.GetStringAsync("/get", ct);
    });
    return Results.Ok(result);
});

app.Run();
public partial class Program { }
