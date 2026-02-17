// Chapter 02 — Advanced Types: Generics, Records, Tuples, Pattern Matching
Console.WriteLine("=== Chapter 02: Advanced Types ===\n");

// ---------- Generics ----------
var intBox = new Box<int>(42);
var strBox = new Box<string>("hello");
Console.WriteLine($"Box<int>: {intBox.Value}, Box<string>: {strBox.Value}");

var stack = new GenericStack<int>();
stack.Push(1); stack.Push(2); stack.Push(3);
Console.WriteLine($"Stack pop: {stack.Pop()}");

// ---------- Records ----------
var p1 = new Person("Alice", 30);
var p2 = new Person("Alice", 30);
Console.WriteLine($"Records equal: {p1 == p2}"); // true — value equality
var p3 = p1 with { Age = 31 };                    // non-destructive mutation
Console.WriteLine($"After with: {p3}");

// ---------- Tuples ----------
var coords = (X: 10, Y: 20);
Console.WriteLine($"Coords: {coords.X}, {coords.Y}");
var (x, y) = coords;  // deconstruction
Console.WriteLine($"Deconstructed: {x}, {y}");

static (int Min, int Max) GetRange(int[] nums) => (nums.Min(), nums.Max());
var (min, max) = GetRange(new[] { 3, 1, 4, 1, 5, 9 });
Console.WriteLine($"Range: {min}–{max}");

// ---------- Value types vs Reference types ----------
var point1 = new Point(1, 2);
var point2 = point1;          // copy (struct)
Console.WriteLine($"Struct copy independent: {point1 == point2}");

// ---------- C# 12+ Collection expressions ----------
int[] nums = [1, 2, 3, 4, 5];
List<string> names = ["Alice", "Bob", "Charlie"];
int[] combined = [..nums, 6, 7, 8];
Console.WriteLine($"Combined: {string.Join(", ", combined)}");

// ---------- Required members ----------
var user = new User { Id = Guid.NewGuid(), Name = "Alice", Email = "alice@ex.com" };
Console.WriteLine($"User: {user.Name} <{user.Email}>");

// ---------- Interfaces with default impl ----------
var greeter = new FriendlyGreeter();
greeter.Greet("Dave");
greeter.GreetLoudly("Eve");

// ── Types ─────────────────────────────────
public class Box<T>
{
    public T Value { get; }
    public Box(T value) => Value = value;
    public override string ToString() => $"Box({Value})";
}

public class GenericStack<T>
{
    private readonly Stack<T> _inner = new();
    public void Push(T item) => _inner.Push(item);
    public T Pop() => _inner.Pop();
    public bool IsEmpty => _inner.Count == 0;
}

public record Person(string Name, int Age);

public readonly record struct Point(int X, int Y);

public class User
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Email { get; init; }
}

public interface IGreeter
{
    void Greet(string name);
    void GreetLoudly(string name) => Greet(name.ToUpper()); // default impl
}

public class FriendlyGreeter : IGreeter
{
    public void Greet(string name) => Console.WriteLine($"Hello, {name}!");
}
