// Chapter 01 — C# Basics
// Run: dotnet run

Console.WriteLine("=== Chapter 01: C# Basics ===\n");

// ---------- Variables & Types ----------
string name = "Alice";
int age = 30;
double pi = 3.14159;
decimal price = 19.99m;   // always use decimal for money
bool isActive = true;
char grade = 'A';
DateTime now = DateTime.UtcNow;

Console.WriteLine($"Name: {name}, Age: {age}, Active: {isActive}");
Console.WriteLine($"Price: {price:C}, Date: {now:yyyy-MM-dd}");

// ---------- Nullable types ----------
int? nullableAge = null;
string? nullableName = null;
string result = nullableName ?? "default";
int safeAge = nullableAge ?? 0;
Console.WriteLine($"Safe age: {safeAge}, Result: {result}");

// ---------- Type conversions ----------
string numStr = "42";
int parsed = int.Parse(numStr);
bool success = int.TryParse("abc", out int tryResult);
Console.WriteLine($"Parsed: {parsed}, TryParse success: {success}");

// ---------- String operations ----------
string text = "  Hello, World!  ";
Console.WriteLine(text.Trim());
Console.WriteLine(text.ToUpper());
Console.WriteLine(text.Replace("World", "C#"));
Console.WriteLine(string.Join(", ", new[] { "a", "b", "c" }));

// ---------- Conditionals ----------
int score = 85;
string letterGrade = score switch
{
    >= 90 => "A",
    >= 80 => "B",
    >= 70 => "C",
    >= 60 => "D",
    _     => "F"
};
Console.WriteLine($"Score {score} = Grade {letterGrade}");

// ---------- Loops ----------
for (int i = 1; i <= 5; i++)
    Console.Write($"{i} ");
Console.WriteLine();

var fruits = new[] { "apple", "banana", "cherry" };
foreach (var fruit in fruits)
    Console.Write($"{fruit} ");
Console.WriteLine();

int counter = 0;
while (counter < 3)
{
    Console.Write($"while:{counter} ");
    counter++;
}
Console.WriteLine();

// ---------- Methods ----------
static int Add(int a, int b) => a + b;
static void Greet(string n, string greeting = "Hello") =>
    Console.WriteLine($"{greeting}, {n}!");

Console.WriteLine($"Add(3,4) = {Add(3, 4)}");
Greet("Bob");
Greet("Charlie", "Hi");

// ---------- Pattern matching ----------
object obj = "hello";
if (obj is string s)
    Console.WriteLine($"It's a string of length {s.Length}");

var items = new List<int> { 1, 2, 3 };
Console.WriteLine(items switch
{
    [] => "empty",
    [var single] => $"one item: {single}",
    [var first, ..] => $"starts with {first}"
});
