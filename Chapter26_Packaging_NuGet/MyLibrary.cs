// Chapter 26 — Packaging: NuGet Library with Analyzers
using System.Runtime.CompilerServices;
namespace MyCompany.Utilities;

/// <summary>Guard helpers — throw on bad input early.</summary>
public static class Guard
{
    public static T NotNull<T>(T? value, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : class => value ?? throw new ArgumentNullException(name);

    public static string NotNullOrWhiteSpace(string? value, [CallerArgumentExpression(nameof(value))] string? name = null)
        => string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("Value cannot be null or whitespace", name)
            : value;

    public static int Positive(int value, [CallerArgumentExpression(nameof(value))] string? name = null)
        => value > 0 ? value : throw new ArgumentOutOfRangeException(name, "Must be positive");

    public static T InRange<T>(T value, T min, T max, [CallerArgumentExpression(nameof(value))] string? name = null)
        where T : IComparable<T>
        => value.CompareTo(min) >= 0 && value.CompareTo(max) <= 0
            ? value
            : throw new ArgumentOutOfRangeException(name, $"Must be between {min} and {max}");
}

/// <summary>Result monad for error handling without exceptions.</summary>
public readonly struct Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? Error { get; }

    private Result(bool ok, T? val, string? err) { IsSuccess = ok; Value = val; Error = err; }
    public static Result<T> Ok(T value) => new(true, value, null);
    public static Result<T> Fail(string error) => new(false, default, error);

    public Result<TOut> Map<TOut>(Func<T, TOut> fn) =>
        IsSuccess ? Result<TOut>.Ok(fn(Value!)) : Result<TOut>.Fail(Error!);

    public T ValueOrDefault(T defaultValue) => IsSuccess ? Value! : defaultValue;
    public override string ToString() => IsSuccess ? $"Ok({Value})" : $"Fail({Error})";
}

/// <summary>Pagination helpers.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}

public static class PaginationExtensions
{
    public static PagedResult<T> ToPagedResult<T>(this IEnumerable<T> source, int page, int pageSize)
    {
        Guard.Positive(page, nameof(page));
        Guard.Positive(pageSize, nameof(pageSize));
        var list = source.ToList();
        var items = list.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return new PagedResult<T>(items, page, pageSize, list.Count);
    }
}
