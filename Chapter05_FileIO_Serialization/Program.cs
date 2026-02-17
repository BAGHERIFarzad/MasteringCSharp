// Chapter 05 — File I/O & JSON Serialization
using System.Text.Json;
using System.Text.Json.Serialization;

Console.WriteLine("=== Chapter 05: File I/O & Serialization ===\n");

// Write & read text
File.WriteAllText("sample.txt", "Hello from C#!\nLine 2\nLine 3");
var lines = File.ReadAllLines("sample.txt");
Console.WriteLine($"Read {lines.Length} lines:");
foreach (var line in lines) Console.WriteLine($"  {line}");

// JSON serialization
var user = new User(Guid.NewGuid(), "Alice", "alice@example.com", DateTime.UtcNow);
var options = new JsonSerializerOptions { WriteIndented = true };
string json = JsonSerializer.Serialize(user, options);
Console.WriteLine($"\nJSON:\n{json}");

var restored = JsonSerializer.Deserialize<User>(json);
Console.WriteLine($"\nRestored: {restored?.Name} <{restored?.Email}>");

// JSON with list
var users = new List<User>
{
    new(Guid.NewGuid(), "Bob", "bob@example.com", DateTime.UtcNow),
    new(Guid.NewGuid(), "Charlie", "charlie@example.com", DateTime.UtcNow)
};
string usersJson = JsonSerializer.Serialize(users, options);
File.WriteAllText("users.json", usersJson);
Console.WriteLine($"\nSaved {users.Count} users to users.json");

var loaded = JsonSerializer.Deserialize<List<User>>(File.ReadAllText("users.json"));
Console.WriteLine($"Loaded {loaded?.Count} users from file");

// StreamReader / StreamWriter
using (var writer = new StreamWriter("stream.txt"))
{
    await writer.WriteLineAsync("StreamWriter line 1");
    await writer.WriteLineAsync("StreamWriter line 2");
}
using (var reader = new StreamReader("stream.txt"))
{
    string? line;
    while ((line = await reader.ReadLineAsync()) != null)
        Console.WriteLine($"Stream: {line}");
}

// Cleanup
File.Delete("sample.txt");
File.Delete("users.json");
File.Delete("stream.txt");
Console.WriteLine("\nDone — temp files cleaned up.");

public record User(
    Guid Id,
    string Name,
    string Email,
    [property: JsonPropertyName("created_at")] DateTime CreatedAt);
