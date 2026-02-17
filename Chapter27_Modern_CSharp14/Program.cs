// Chapter 27 — Modern C# 14: All New Features
Console.WriteLine("=== Chapter 27: Modern C# 14 Features ===\n");

// ── Collection Expressions (C# 12) ────────────────────────
int[]         nums   = [1, 2, 3, 4, 5];
List<string>  names  = ["Alice", "Bob", "Charlie"];
int[]         spread = [..nums, 6, 7, 8];
Console.WriteLine($"Collection expr: [{string.Join(", ", spread)}]");

// ── Primary Constructors (C# 12) ──────────────────────────
var logger  = new AppLogger("MyApp");
var service = new OrderService(logger, 3);
service.Process("order-1");

// ── Field Keyword (C# 14) ─────────────────────────────────
var product = new Product { Name = "  Widget  ", Price = 29.99m };
Console.WriteLine($"\nProduct: '{product.Name}' ${product.Price}");

// ── Null-conditional assignment (C# 14) ───────────────────
Customer? customer = null;
customer?.UpdateName("Alice");  // safe, no NRE

customer = new Customer("Bob");
customer?.UpdateName("Robert");
Console.WriteLine($"Customer: {customer?.Name}");

// ── Pattern Matching enhancements ─────────────────────────
object[] vals = [42, "hello", 3.14, true, null!, new List<int>()];
foreach (var v in vals)
{
    var desc = v switch
    {
        int n when n > 0                  => $"positive int: {n}",
        int n                             => $"non-positive int: {n}",
        string { Length: > 3 } s         => $"long string: '{s}'",
        string s                          => $"short string: '{s}'",
        double d                          => $"double: {d}",
        bool b                            => $"bool: {b}",
        null                              => "null",
        IList<int> { Count: 0 }          => "empty list",
        _                                 => $"other: {v}"
    };
    Console.WriteLine($"  {desc}");
}

// ── Required members ──────────────────────────────────────
var order = new Order { Id = Guid.NewGuid(), CustomerId = Guid.NewGuid(), Total = 99.99m };
Console.WriteLine($"\nOrder: {order.Id} Total={order.Total}");

// ── Raw string literals ───────────────────────────────────
string json = """
    {
        "name": "Alice",
        "age": 30,
        "email": "alice@example.com"
    }
    """;
Console.WriteLine($"\nRaw string JSON length: {json.Length}");

// ── List patterns ─────────────────────────────────────────
int[][] testCases = [[1, 2, 3], [], [42], [1, 2, 3, 4, 5]];
foreach (var arr in testCases)
{
    var label = arr switch
    {
        []          => "empty",
        [var x]     => $"single: {x}",
        [var f, var s] => $"pair: {f},{s}",
        [var h, ..] => $"many, starts with {h}"
    };
    Console.WriteLine($"  [{string.Join(",", arr)}] → {label}");
}

// ── Types ──────────────────────────────────────────────────
public class AppLogger(string appName)
{
    public void Log(string msg) => Console.WriteLine($"[{appName}] {msg}");
}

public class OrderService(AppLogger logger, int maxRetries)
{
    public void Process(string orderId)
    {
        logger.Log($"Processing {orderId} (maxRetries={maxRetries})");
    }
}

public class Product
{
    public string Name
    {
        get => field;
        set => field = value?.Trim() ?? throw new ArgumentNullException(nameof(value));
    }

    public decimal Price
    {
        get => field;
        set => field = value >= 0 ? Math.Round(value, 2) : throw new ArgumentException("Price must be >= 0");
    }
}

public class Customer(string name)
{
    public string Name { get; private set; } = name;
    public void UpdateName(string newName) => Name = newName;
}

public class Order
{
    public required Guid Id { get; init; }
    public required Guid CustomerId { get; init; }
    public required decimal Total { get; init; }
}
