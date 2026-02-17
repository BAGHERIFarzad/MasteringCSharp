// Chapter 04 — Exception Handling & Result Pattern
Console.WriteLine("=== Chapter 04: Exception Handling ===\n");

// Basic try/catch/finally
try
{
    int result = Divide(10, 0);
    Console.WriteLine(result);
}
catch (DivideByZeroException ex)
{
    Console.WriteLine($"DivideByZero: {ex.Message}");
}
catch (Exception ex) when (ex.Message.Contains("special"))
{
    Console.WriteLine($"Filtered: {ex.Message}");
}
finally
{
    Console.WriteLine("Finally always runs");
}

// Custom exceptions
try { ValidateAge(-5); }
catch (ArgumentOutOfRangeException ex) { Console.WriteLine($"Validation: {ex.Message}"); }

// Result pattern (avoid throwing for expected errors)
var ok     = Result<int>.Ok(42);
var failed = Result<int>.Fail("Something went wrong");

Process(ok);
Process(failed);

// Result with parsing
var r1 = SafeParse("123");
var r2 = SafeParse("abc");
Console.WriteLine(r1.IsSuccess ? $"Parsed: {r1.Value}" : $"Error: {r1.Error}");
Console.WriteLine(r2.IsSuccess ? $"Parsed: {r2.Value}" : $"Error: {r2.Error}");

// Exception filters & re-throw
try { RiskyOperation(); }
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Caught: {ex.Message}");
    // throw;  // re-throw preserves stack trace
}

static int Divide(int a, int b) => b == 0 ? throw new DivideByZeroException() : a / b;

static void ValidateAge(int age)
{
    ArgumentOutOfRangeException.ThrowIfNegative(age);
}

static void Process(Result<int> result)
{
    if (result.IsSuccess)
        Console.WriteLine($"OK: {result.Value}");
    else
        Console.WriteLine($"FAIL: {result.Error}");
}

static Result<int> SafeParse(string s) =>
    int.TryParse(s, out var n)
        ? Result<int>.Ok(n)
        : Result<int>.Fail($"'{s}' is not a valid integer");

static void RiskyOperation() =>
    throw new InvalidOperationException("Something failed");

// ── Types ──────────────────────────────────────────────────
public sealed record Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }

    private Result(bool success, T? value, string? error)
    {
        IsSuccess = success; Value = value; Error = error;
    }

    public static Result<T> Ok(T value) => new(true, value, null);
    public static Result<T> Fail(string error) => new(false, default, error);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<string, TResult> onFailure) =>
        IsSuccess ? onSuccess(Value!) : onFailure(Error!);
}

public class OrderNotFoundException : Exception
{
    public Guid OrderId { get; }
    public OrderNotFoundException(Guid id)
        : base($"Order {id} not found") => OrderId = id;
}
