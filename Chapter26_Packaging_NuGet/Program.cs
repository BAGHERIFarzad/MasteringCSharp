using MyCompany.Utilities;
Console.WriteLine("=== Chapter 26: Packaging & NuGet ===\n");

// Guard
try { Guard.NotNullOrWhiteSpace(""); } catch (ArgumentException ex) { Console.WriteLine($"Guard caught: {ex.Message}"); }
try { Guard.Positive(-1); } catch (ArgumentOutOfRangeException ex) { Console.WriteLine($"Guard caught: {ex.Message}"); }

// Result<T>
var ok   = Result<int>.Ok(42);
var fail = Result<int>.Fail("not found");
Console.WriteLine($"ok.Map(x=>x*2) = {ok.Map(x => x * 2)}");
Console.WriteLine($"fail.ValueOrDefault(-1) = {fail.ValueOrDefault(-1)}");

// Pagination
var data = Enumerable.Range(1, 100).ToList();
var paged = data.ToPagedResult(page: 3, pageSize: 10);
Console.WriteLine($"\nPage {paged.Page}/{paged.TotalPages}, Items: {string.Join(",", paged.Items)}, HasNext: {paged.HasNextPage}");
