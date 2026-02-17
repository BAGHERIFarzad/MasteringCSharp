// Chapter 07 — OOP: Classes, Inheritance, Polymorphism
Console.WriteLine("=== Chapter 07: OOP ===\n");

// Instantiation & properties
var circle = new Circle(5.0);
var rect   = new Rectangle(4.0, 6.0);
var tri    = new Triangle(3.0, 4.0, 5.0);

Shape[] shapes = [circle, rect, tri];
foreach (var shape in shapes)
{
    Console.WriteLine($"{shape.GetType().Name,-12} Area={shape.Area:F2,-10} Perimeter={shape.Perimeter:F2}");
}

// Polymorphism
Console.WriteLine($"\nTotal area: {shapes.Sum(s => s.Area):F2}");

// Sealed class
var config = AppConfig.Instance;
config.Set("theme", "dark");
Console.WriteLine($"Config theme: {config.Get("theme")}");

// Static members
Console.WriteLine($"Shapes created: {Shape.InstanceCount}");

// Abstract class
var animals = new Animal[] { new Dog("Rex"), new Cat("Whiskers") };
foreach (var a in animals)
{
    a.Breathe();
    a.MakeSound();
}

// ── Shapes hierarchy ────────────────────────────
public abstract class Shape
{
    private static int _instanceCount;
    public static int InstanceCount => _instanceCount;

    protected Shape() => Interlocked.Increment(ref _instanceCount);

    public abstract double Area { get; }
    public abstract double Perimeter { get; }

    public virtual string Describe() =>
        $"{GetType().Name}: area={Area:F2}, perimeter={Perimeter:F2}";
}

public class Circle : Shape
{
    private readonly double _r;
    public Circle(double radius) => _r = radius;
    public override double Area => Math.PI * _r * _r;
    public override double Perimeter => 2 * Math.PI * _r;
}

public class Rectangle : Shape
{
    private readonly double _w, _h;
    public Rectangle(double w, double h) { _w = w; _h = h; }
    public override double Area => _w * _h;
    public override double Perimeter => 2 * (_w + _h);
}

public class Triangle : Shape
{
    private readonly double _a, _b, _c;
    public Triangle(double a, double b, double c) { _a = a; _b = b; _c = c; }
    public override double Area
    {
        get { double s = Perimeter / 2; return Math.Sqrt(s * (s-_a) * (s-_b) * (s-_c)); }
    }
    public override double Perimeter => _a + _b + _c;
}

// Singleton
public sealed class AppConfig
{
    private static readonly AppConfig _instance = new();
    private readonly Dictionary<string, string> _data = new();
    private AppConfig() { }
    public static AppConfig Instance => _instance;
    public void Set(string key, string value) => _data[key] = value;
    public string? Get(string key) => _data.GetValueOrDefault(key);
}

public abstract class Animal
{
    public string Name { get; }
    protected Animal(string name) => Name = name;
    public void Breathe() => Console.WriteLine($"{Name} breathes.");
    public abstract void MakeSound();
}

public class Dog : Animal
{
    public Dog(string name) : base(name) { }
    public override void MakeSound() => Console.WriteLine($"{Name}: Woof!");
}

public class Cat : Animal
{
    public Cat(string name) : base(name) { }
    public override void MakeSound() => Console.WriteLine($"{Name}: Meow!");
}
