// Chapter 28 — How to USE the generated code
// (This compiles once you reference the generator project)
namespace Chapter28.Usage;

// ── Generated ToString ─────────────────────────────────────
// Attribute triggers the generator
// [GenerateToString]
// public partial class Customer
// {
//     public Guid Id { get; set; }
//     public string Name { get; set; } = "";
//     public string Email { get; set; } = "";
// }
// Generated output:
// partial class Customer
// {
//     public override string ToString() =>
//         $"Customer { Id = {Id}, Name = {Name}, Email = {Email} }";
// }

// ── Generated Strongly-Typed ID ────────────────────────────
// [StronglyTypedId]
// public readonly partial record struct OrderId;
//
// Generated output:
// public readonly partial record struct OrderId(Guid Value)
// {
//     public static OrderId New() => new(Guid.NewGuid());
//     public static OrderId Empty => new(Guid.Empty);
//     ... etc
// }
//
// Usage:
// var orderId  = OrderId.New();       // type-safe!
// var userId   = UserId.New();
// orderId = userId;  // ← Compile error! Type safety!

// ── Roslyn Analyzer Example ────────────────────────────────
// The NoDateTimeNowAnalyzer flags this:
//   var now = DateTime.Now;  ← Warning: Use ITimeProvider instead
//
// The NoHttpClientAnalyzer flags this:
//   var client = new HttpClient();  ← Error: Use IHttpClientFactory
