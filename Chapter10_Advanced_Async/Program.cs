// Chapter 10 — Advanced Async: ValueTask, Channels, IAsyncEnumerable
using System.Threading.Channels;

Console.WriteLine("=== Chapter 10: Advanced Async ===\n");

// IAsyncEnumerable — stream data
await foreach (var item in GenerateItemsAsync(5))
    Console.Write($"{item} ");
Console.WriteLine();

// Channel — producer/consumer
var channel = Channel.CreateBounded<int>(capacity: 10);
var producer = ProduceAsync(channel.Writer, 8);
var consumer = ConsumeAsync(channel.Reader);
await Task.WhenAll(producer, consumer);

// ValueTask — avoid allocation when already cached
var cache = new SimpleCache();
Console.WriteLine($"\nFirst call:  {await cache.GetValueAsync(1)}");
Console.WriteLine($"Second call: {await cache.GetValueAsync(1)}"); // cached

// TaskCompletionSource — bridge callback → async
var result = await WrapCallbackAsync();
Console.WriteLine($"\nCallback bridged: {result}");

static async IAsyncEnumerable<string> GenerateItemsAsync(int count)
{
    for (int i = 1; i <= count; i++)
    {
        await Task.Delay(20);
        yield return $"item-{i}";
    }
}

static async Task ProduceAsync(ChannelWriter<int> writer, int count)
{
    for (int i = 1; i <= count; i++)
    {
        await writer.WriteAsync(i);
        Console.Write($"Produced:{i} ");
    }
    writer.Complete();
}

static async Task ConsumeAsync(ChannelReader<int> reader)
{
    await foreach (var item in reader.ReadAllAsync())
        Console.Write($"Consumed:{item} ");
    Console.WriteLine();
}

static Task<string> WrapCallbackAsync()
{
    var tcs = new TaskCompletionSource<string>();
    // Simulate callback-based API
    _ = Task.Run(async () =>
    {
        await Task.Delay(50);
        tcs.SetResult("callback-result");
    });
    return tcs.Task;
}

public class SimpleCache
{
    private readonly Dictionary<int, string> _cache = new();

    public ValueTask<string> GetValueAsync(int key)
    {
        if (_cache.TryGetValue(key, out var cached))
        {
            Console.Write("(from-cache) ");
            return ValueTask.FromResult(cached);  // no allocation!
        }
        return new ValueTask<string>(FetchAndCacheAsync(key));
    }

    private async Task<string> FetchAndCacheAsync(int key)
    {
        await Task.Delay(30);
        var value = $"value-for-{key}";
        _cache[key] = value;
        return value;
    }
}
