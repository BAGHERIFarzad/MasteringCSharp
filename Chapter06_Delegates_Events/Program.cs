// Chapter 06 — Delegates, Events, Func/Action
Console.WriteLine("=== Chapter 06: Delegates & Events ===\n");

// Func<> and Action<>
Func<int, int, int> add = (a, b) => a + b;
Func<string, bool> isEmail = s => s.Contains('@');
Action<string> print = msg => Console.WriteLine(msg);

Console.WriteLine($"add(3,4) = {add(3, 4)}");
Console.WriteLine($"isEmail: {isEmail("hello@world.com")}");
print("Hello from Action!");

// Multi-cast delegate
Action<string> logger = msg => Console.WriteLine($"[LOG] {msg}");
logger += msg => Console.WriteLine($"[FILE] {msg}");
logger += msg => Console.WriteLine($"[TEL] {msg}");
logger("Order created");

// Events
var cart = new ShoppingCart();
cart.ItemAdded += (s, e) => Console.WriteLine($"+ Added: {e.ProductName} x{e.Quantity} = ${e.Price}");
cart.ItemAdded += (s, e) => Console.WriteLine($"  (cart now has {cart.Count} items)");
cart.TotalChanged += (s, e) => Console.WriteLine($"  Total changed: ${e.OldTotal:F2} → ${e.NewTotal:F2}");

cart.AddItem("Apple", 3, 0.50m);
cart.AddItem("Banana", 2, 0.30m);
cart.AddItem("Coffee", 1, 4.99m);

// Higher-order functions
var nums = Enumerable.Range(1, 10).ToList();
Console.WriteLine($"\nPipeline result: {Pipeline(nums, n => n * n, n => n % 2 == 0, n => n)}");

static int Pipeline(List<int> source, Func<int,int> transform, Func<int,bool> filter, Func<int,int> select) =>
    source.Select(transform).Where(filter).Select(select).Sum();

// Predicate composition
Predicate<int> isEven = n => n % 2 == 0;
Predicate<int> isPositive = n => n > 0;
Predicate<int> both = n => isEven(n) && isPositive(n);
Console.WriteLine($"\nBoth(4): {both(4)}, Both(-2): {both(-2)}, Both(3): {both(3)}");

// ── Event infrastructure ───────────────────────────────────
public class ItemAddedEventArgs : EventArgs
{
    public string ProductName { get; init; } = "";
    public int Quantity { get; init; }
    public decimal Price { get; init; }
}

public class TotalChangedEventArgs : EventArgs
{
    public decimal OldTotal { get; init; }
    public decimal NewTotal { get; init; }
}

public class ShoppingCart
{
    private readonly List<(string Name, int Qty, decimal Price)> _items = new();

    public event EventHandler<ItemAddedEventArgs>? ItemAdded;
    public event EventHandler<TotalChangedEventArgs>? TotalChanged;

    public int Count => _items.Count;
    public decimal Total => _items.Sum(i => i.Price * i.Qty);

    public void AddItem(string name, int qty, decimal price)
    {
        var oldTotal = Total;
        _items.Add((name, qty, price));
        OnItemAdded(new ItemAddedEventArgs { ProductName = name, Quantity = qty, Price = price * qty });
        OnTotalChanged(new TotalChangedEventArgs { OldTotal = oldTotal, NewTotal = Total });
    }

    protected virtual void OnItemAdded(ItemAddedEventArgs e) => ItemAdded?.Invoke(this, e);
    protected virtual void OnTotalChanged(TotalChangedEventArgs e) => TotalChanged?.Invoke(this, e);
}
