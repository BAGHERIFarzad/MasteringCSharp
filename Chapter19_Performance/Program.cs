// Chapter 19 — Performance: Span<T>, ArrayPool, ObjectPool, Benchmarks
using System.Buffers;
using System.Runtime.InteropServices;

Console.WriteLine("=== Chapter 19: Performance ===\n");

// Span<T> — zero allocation slicing
string csv = "Alice,30,Engineer;Bob,25,Designer;Charlie,35,Manager";
ParseCsvWithSpan(csv.AsSpan());

// ArrayPool — reuse buffers
Console.WriteLine("\n--- ArrayPool ---");
var pool = ArrayPool<byte>.Shared;
byte[] buffer = pool.Rent(1024);
try
{
    Console.WriteLine($"Rented buffer size: {buffer.Length}");
    buffer[0] = 42;
    Console.WriteLine($"buffer[0] = {buffer[0]}");
}
finally { pool.Return(buffer, clearArray: true); }

// MemoryMarshal for fast parsing
Console.WriteLine("\n--- MemoryMarshal ---");
byte[] data = System.Text.Encoding.UTF8.GetBytes("Hello, World!");
var span = new ReadOnlySpan<byte>(data);
Console.WriteLine($"First char: {(char)span[0]}, Length: {span.Length}");

// String pooling / interning
string a = string.Intern("hello");
string b = string.Intern("hello");
Console.WriteLine($"\nInterned strings same ref: {ReferenceEquals(a, b)}");

// ValueTask to avoid allocation on hot path
var cache = new FastCache();
Console.WriteLine($"\nCold: {await cache.GetAsync("key1")}");
Console.WriteLine($"Warm: {await cache.GetAsync("key1")}");  // ValueTask, no alloc

// Stack allocation
Console.WriteLine("\n--- stackalloc ---");
Span<int> stackNums = stackalloc int[5];
for (int i = 0; i < 5; i++) stackNums[i] = i * i;
Console.WriteLine($"Stack nums: {string.Join(", ", stackNums.ToArray())}");

static void ParseCsvWithSpan(ReadOnlySpan<char> data)
{
    int rowNum = 0;
    while (!data.IsEmpty)
    {
        int rowEnd = data.IndexOf(';');
        var row = rowEnd >= 0 ? data[..rowEnd] : data;
        data = rowEnd >= 0 ? data[(rowEnd + 1)..] : ReadOnlySpan<char>.Empty;
        rowNum++;
        int col = 0;
        while (!row.IsEmpty)
        {
            int commaIdx = row.IndexOf(',');
            var field = commaIdx >= 0 ? row[..commaIdx] : row;
            row = commaIdx >= 0 ? row[(commaIdx + 1)..] : ReadOnlySpan<char>.Empty;
            Console.WriteLine($"  Row{rowNum} Col{++col}: {new string(field)}");
        }
    }
}

public class FastCache
{
    private readonly Dictionary<string, string> _cache = new();
    public ValueTask<string> GetAsync(string key)
    {
        if (_cache.TryGetValue(key, out var v))
            return ValueTask.FromResult(v);    // no allocation!
        return new ValueTask<string>(FetchAsync(key));
    }
    private async Task<string> FetchAsync(string key)
    {
        await Task.Delay(10); var v = $"value-{key}"; _cache[key] = v; return v;
    }
}
