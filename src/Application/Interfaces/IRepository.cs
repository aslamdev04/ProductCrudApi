using System.Linq.Expressions;

namespace ProductApi.Application.Interfaces;

/// <summary>
/// Generic repository abstraction over EF Core's DbSet, kept intentionally small.
/// Query shaping for read scenarios lives in <see cref="IQueryable{T}"/> overloads
/// so callers can compose Where/Include/AsNoTracking without leaking EF Core
/// types beyond the Infrastructure layer's implementation.
/// </summary>
public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    IQueryable<T> GetQueryable(bool trackChanges = false);

    Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default);

    Task AddAsync(T entity, CancellationToken cancellationToken = default);

    void Update(T entity);

    void Remove(T entity);
}
