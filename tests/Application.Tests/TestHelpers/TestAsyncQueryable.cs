using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Query;

namespace Application.Tests.TestHelpers;

/// <summary>
/// EF Core's async LINQ operators (CountAsync, ToListAsync, FirstOrDefaultAsync,
/// etc.) require the underlying IQueryable's provider to implement
/// IAsyncQueryProvider. A plain in-memory List&lt;T&gt;.AsQueryable() doesn't
/// satisfy that, so calling those extensions on mocked repository results
/// throws InvalidOperationException at test time.
///
/// This pair of types (TestAsyncQueryProvider + TestAsyncEnumerable) wraps an
/// ordinary in-memory IQueryable so it also implements IAsyncQueryProvider,
/// letting service-layer unit tests use plain Lists/AsQueryable() as repository
/// mock return values without needing a real database.
/// </summary>
public class TestAsyncEnumerable<T> : EnumerableQuery<T>, IAsyncEnumerable<T>, IQueryable<T>
{
    public TestAsyncEnumerable(IEnumerable<T> enumerable) : base(enumerable) { }

    public TestAsyncEnumerable(Expression expression) : base(expression) { }

    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        return new TestAsyncEnumerator<T>(this.AsEnumerable().GetEnumerator());
    }

    IQueryProvider IQueryable.Provider => new TestAsyncQueryProvider<T>(this);
}

public class TestAsyncEnumerator<T> : IAsyncEnumerator<T>
{
    private readonly IEnumerator<T> _inner;

    public TestAsyncEnumerator(IEnumerator<T> inner)
    {
        _inner = inner;
    }

    public T Current => _inner.Current;

    public ValueTask<bool> MoveNextAsync() => ValueTask.FromResult(_inner.MoveNext());

    public ValueTask DisposeAsync()
    {
        _inner.Dispose();
        return ValueTask.CompletedTask;
    }
}

public class TestAsyncQueryProvider<TEntity> : IAsyncQueryProvider
{
    private readonly IQueryProvider _inner;

    public TestAsyncQueryProvider(IQueryProvider inner)
    {
        _inner = inner;
    }

    public IQueryable CreateQuery(Expression expression) => new TestAsyncEnumerable<TEntity>(expression);

    public IQueryable<TElement> CreateQuery<TElement>(Expression expression) => new TestAsyncEnumerable<TElement>(expression);

    public object? Execute(Expression expression) => _inner.Execute(expression);

    public TResult Execute<TResult>(Expression expression) => _inner.Execute<TResult>(expression);

    public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
    {
        // TResult here is Task<TItem>; unwrap, run synchronously over the in-memory
        // data, and rewrap, which is sufficient for unit tests that don't truly
        // need concurrency, only the async API surface.
        var expectedResultType = typeof(TResult).GetGenericArguments()[0];
        var executionResult = typeof(IQueryProvider)
            .GetMethod(nameof(IQueryProvider.Execute), 1, new[] { typeof(Expression) })!
            .MakeGenericMethod(expectedResultType)
            .Invoke(_inner, new object[] { expression });

        var taskFromResultMethod = typeof(Task).GetMethod(nameof(Task.FromResult))!
            .MakeGenericMethod(expectedResultType);

        return (TResult)taskFromResultMethod.Invoke(null, new[] { executionResult })!;
    }
}

public static class QueryableExtensions
{
    /// <summary>
    /// Wraps a regular in-memory IQueryable (e.g. from a List&lt;T&gt;.AsQueryable())
    /// so EF Core's async LINQ extension methods work against it in tests.
    /// Use this when setting up repository mocks that the service under test
    /// will call CountAsync/ToListAsync/FirstOrDefaultAsync against.
    /// </summary>
    public static IQueryable<T> AsAsyncQueryable<T>(this IEnumerable<T> source)
    {
        return new TestAsyncEnumerable<T>(source);
    }
}
