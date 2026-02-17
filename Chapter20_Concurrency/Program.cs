// Chapter 20 — Concurrency: Channels, Parallel, Thread-safe Collections
using System.Collections.Concurrent;
using System.Threading.Channels;

Console.WriteLine("=== Chapter 20: Concurrency ===\n");

// Channel producer/consumer pipeline
Console.WriteLine("--- Channel Pipeline ---");
var rawChannel    = Channel.CreateBounded<string>(100);
var parsedChannel = Channel.CreateBounded<int>(100);
var resultChannel = Channel.CreateBounded<string>(100);

var p1 = ProduceStringsAsync(rawChannel.Writer, 10);
var p2 = ParseIntsAsync(rawChannel.Reader, parsedChannel.Writer);
var p3 = ProcessIntsAsync(parsedChannel.Reader, resultChannel.Writer);
var consumer = ConsumeResultsAsync(resultChannel.Reader);

await Task.WhenAll(p1, p2, p3, consumer);

// ConcurrentDictionary
Console.WriteLine("\n--- ConcurrentDictionary ---");
var counts = new ConcurrentDictionary<string, int>();
var tasks = Enumerable.Range(1, 100).Select(_ => Task.Run(() =>
{
    counts.AddOrUpdate("total", 1, (_, v) => v + 1);
}));
await Task.WhenAll(tasks);
Console.WriteLine($"Final count: {counts["total"]}");

// Parallel.ForEach
Console.WriteLine("\n--- Parallel.ForEach ---");
var items = Enumerable.Range(1, 8).ToList();
var bag = new ConcurrentBag<int>();
Parallel.ForEach(items, new ParallelOptions { MaxDegreeOfParallelism = 4 }, item =>
{
    Thread.Sleep(20);
    bag.Add(item * item);
});
Console.WriteLine($"Bag sum: {bag.Sum()}");

// SemaphoreSlim for throttling
Console.WriteLine("\n--- Throttled Tasks (semaphore) ---");
var semaphore = new SemaphoreSlim(3); // max 3 concurrent
var throttledTasks = Enumerable.Range(1, 8).Select(async i =>
{
    await semaphore.WaitAsync();
    try { await Task.Delay(50); Console.Write($"T{i} "); }
    finally { semaphore.Release(); }
});
await Task.WhenAll(throttledTasks);
Console.WriteLine();

static async Task ProduceStringsAsync(ChannelWriter<string> w, int count)
{
    for (int i = 1; i <= count; i++) { await w.WriteAsync($"{i}"); }
    w.Complete();
}
static async Task ParseIntsAsync(ChannelReader<string> r, ChannelWriter<int> w)
{
    await foreach (var s in r.ReadAllAsync()) await w.WriteAsync(int.Parse(s));
    w.Complete();
}
static async Task ProcessIntsAsync(ChannelReader<int> r, ChannelWriter<string> w)
{
    await foreach (var n in r.ReadAllAsync()) await w.WriteAsync($"processed:{n*n}");
    w.Complete();
}
static async Task ConsumeResultsAsync(ChannelReader<string> r)
{
    await foreach (var s in r.ReadAllAsync()) Console.Write($"{s} ");
    Console.WriteLine();
}
