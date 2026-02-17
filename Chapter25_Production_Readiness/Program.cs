// Chapter 25 — Production Readiness: Health Checks, Graceful Shutdown, Metrics
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Health Checks
builder.Services.AddHealthChecks()
    .AddCheck("self",        () => HealthCheckResult.Healthy("API is running"))
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"])
    .AddCheck<RedisHealthCheck>("redis",       tags: ["ready"])
    .AddCheck<ExternalApiHealthCheck>("payment-api", tags: ["ready"]);

// Graceful shutdown timeout
builder.Services.Configure<HostOptions>(o =>
    o.ShutdownTimeout = TimeSpan.FromSeconds(30));

var app = builder.Build();

// Liveness probe (is process alive?)
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });

// Readiness probe (is app ready to serve traffic?)
app.MapHealthChecks("/health/ready", new()
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = async (ctx, report) =>
    {
        ctx.Response.ContentType = "application/json";
        var result = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration = e.Value.Duration.TotalMilliseconds
            })
        };
        await ctx.Response.WriteAsJsonAsync(result);
    }
});

// Startup probe
app.MapGet("/health/startup", () => Results.Ok(new { started = true, at = DateTime.UtcNow }));

// Graceful shutdown with CancellationToken
app.MapGet("/api/work", async (CancellationToken ct) =>
{
    try
    {
        await Task.Delay(TimeSpan.FromSeconds(2), ct);
        return Results.Ok("Work completed");
    }
    catch (OperationCanceledException)
    {
        return Results.StatusCode(503);
    }
});

// App info endpoint (useful for deployments)
app.MapGet("/api/info", () => Results.Ok(new
{
    version     = "1.0.0",
    environment = app.Environment.EnvironmentName,
    buildDate   = "2026-01-01",
    dotnetVersion = Environment.Version.ToString()
}));

app.Run();

// ── Custom Health Checks ───────────────────────────────────
public class DatabaseHealthCheck : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext ctx, CancellationToken ct = default)
    {
        try
        {
            await Task.Delay(10, ct); // simulate DB ping
            return HealthCheckResult.Healthy("PostgreSQL connected", new Dictionary<string, object>
            {
                ["latency_ms"] = 10,
                ["pool_size"]  = 20,
                ["active"]     = 3
            });
        }
        catch (Exception ex) { return HealthCheckResult.Unhealthy(ex.Message); }
    }
}

public class RedisHealthCheck : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext ctx, CancellationToken ct = default)
    {
        try
        {
            await Task.Delay(5, ct);
            return HealthCheckResult.Healthy("Redis connected");
        }
        catch (Exception ex) { return HealthCheckResult.Degraded(ex.Message); }
    }
}

public class ExternalApiHealthCheck : IHealthCheck
{
    private readonly IHttpClientFactory _http;
    public ExternalApiHealthCheck(IHttpClientFactory http) => _http = http;
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext ctx, CancellationToken ct = default)
    {
        try
        {
            var client = _http.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(3);
            // var resp = await client.GetAsync("https://api.payment.com/health", ct);
            return HealthCheckResult.Healthy("Payment API reachable");
        }
        catch (Exception ex) { return HealthCheckResult.Unhealthy($"Payment API unreachable: {ex.Message}"); }
    }
}
public partial class Program { }
