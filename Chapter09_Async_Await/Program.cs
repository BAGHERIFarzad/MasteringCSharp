// Chapter 09 — Async/Await Fundamentals
Console.WriteLine("=== Chapter 09: Async/Await ===\n");

// Basic async
var data = await FetchDataAsync("endpoint-1");
Console.WriteLine($"Fetched: {data}");

// Sequential vs Parallel
Console.WriteLine("\n--- Sequential (slow) ---");
var sw = System.Diagnostics.Stopwatch.StartNew();
var r1 = await FetchDataAsync("ep1");
var r2 = await FetchDataAsync("ep2");
var r3 = await FetchDataAsync("ep3");
sw.Stop(); Console.WriteLine($"Sequential: {sw.ElapsedMilliseconds}ms");

Console.WriteLine("\n--- Parallel (fast) ---");
sw.Restart();
var tasks = new[] { FetchDataAsync("ep1"), FetchDataAsync("ep2"), FetchDataAsync("ep3") };
var results = await Task.WhenAll(tasks);
sw.Stop(); Console.WriteLine($"Parallel: {sw.ElapsedMilliseconds}ms — results: {string.Join(", ", results)}");

// WhenAny (first to complete)
var first = await Task.WhenAny(FetchDataAsync("fast"), FetchDataAsync("slow"));
Console.WriteLine($"\nFirst result: {await first}");

// Cancellation
Console.WriteLine("\n--- Cancellation ---");
using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(150));
try
{
    var result = await LongRunningAsync(cts.Token);
    Console.WriteLine($"Completed: {result}");
}
catch (OperationCanceledException)
{
    Console.WriteLine("Cancelled after timeout!");
}

// Error handling
var safeResult = await SafeAsync();
Console.WriteLine($"\nSafe result: {safeResult}");

// Progress reporting
var progress = new Progress<int>(pct => Console.Write($"\r  Progress: {pct}%  "));
await WorkWithProgressAsync(progress);
Console.WriteLine();

static async Task<string> FetchDataAsync(string endpoint, CancellationToken ct = default)
{
    await Task.Delay(50, ct);   // simulate network call
    return $"data-from-{endpoint}";
}

static async Task<string> LongRunningAsync(CancellationToken ct)
{
    for (int i = 0; i < 10; i++)
    {
        ct.ThrowIfCancellationRequested();
        await Task.Delay(50, ct);
    }
    return "done";
}

static async Task<string> SafeAsync()
{
    try { return await FetchDataAsync("bad-endpoint"); }
    catch { return "fallback-value"; }
}

static async Task WorkWithProgressAsync(IProgress<int> progress)
{
    for (int i = 0; i <= 100; i += 20)
    {
        await Task.Delay(30);
        progress.Report(i);
    }
}
