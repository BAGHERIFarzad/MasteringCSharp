// Chapter 03 — Collections & LINQ
Console.WriteLine("=== Chapter 03: Collections & LINQ ===\n");

var numbers = Enumerable.Range(1, 20).ToList();

// Filtering & projection
var evenSquares = numbers.Where(n => n % 2 == 0).Select(n => n * n).ToList();
Console.WriteLine($"Even squares: {string.Join(", ", evenSquares)}");

// Aggregation
Console.WriteLine($"Sum={numbers.Sum()} Avg={numbers.Average():F1} Max={numbers.Max()} Min={numbers.Min()}");

// GroupBy
var grouped = numbers.GroupBy(n => n % 3 == 0 ? "FizzBuzz" : n % 3 == 0 ? "Fizz" : "other");
foreach (var g in grouped) Console.WriteLine($"  {g.Key}: {g.Count()} items");

// OrderBy / ThenBy
var words = new[] { "banana", "apple", "cherry", "apricot" };
var sorted = words.OrderBy(w => w[0]).ThenBy(w => w).ToList();
Console.WriteLine($"Sorted: {string.Join(", ", sorted)}");

// Distinct / Union / Intersect / Except
var a = new[] { 1, 2, 3, 4, 5 };
var b = new[] { 3, 4, 5, 6, 7 };
Console.WriteLine($"Union:     {string.Join(" ", a.Union(b))}");
Console.WriteLine($"Intersect: {string.Join(" ", a.Intersect(b))}");
Console.WriteLine($"Except:    {string.Join(" ", a.Except(b))}");

// Take / Skip / TakeWhile / SkipWhile
Console.WriteLine($"Take(3):   {string.Join(" ", numbers.Take(3))}");
Console.WriteLine($"Skip(17):  {string.Join(" ", numbers.Skip(17))}");

// Any / All / Count
Console.WriteLine($"Any>10: {numbers.Any(n => n > 10)}");
Console.WriteLine($"All>0:  {numbers.All(n => n > 0)}");
Console.WriteLine($"Count>10: {numbers.Count(n => n > 10)}");

// Join
var customers = new List<Customer>
{
    new(1, "Alice"), new(2, "Bob"), new(3, "Charlie")
};
var orders = new List<Order>
{
    new(101, 1, 250m), new(102, 1, 100m), new(103, 2, 50m)
};

var joined = customers.Join(orders, c => c.Id, o => o.CustomerId,
    (c, o) => new { c.Name, o.Total });
foreach (var j in joined) Console.WriteLine($"  {j.Name}: ${j.Total}");

// SelectMany (flatten)
var sentences = new[] { "hello world", "foo bar baz" };
var allWords = sentences.SelectMany(s => s.Split(' ')).ToList();
Console.WriteLine($"All words: {string.Join(", ", allWords)}");

// Zip
var keys = new[] { "a", "b", "c" };
var vals = new[] { 1, 2, 3 };
var zipped = keys.Zip(vals).Select(p => $"{p.First}={p.Second}");
Console.WriteLine($"Zipped: {string.Join(", ", zipped)}");

// Dictionary tricks
var freq = words.GroupBy(w => w[0]).ToDictionary(g => g.Key, g => g.Count());
foreach (var kv in freq) Console.WriteLine($"  '{kv.Key}': {kv.Value}");

// HashSet for fast lookup
var uniqueNums = new HashSet<int>(new[] { 1, 2, 2, 3, 3, 3 });
Console.WriteLine($"Unique count: {uniqueNums.Count}");

record Customer(int Id, string Name);
record Order(int Id, int CustomerId, decimal Total);
