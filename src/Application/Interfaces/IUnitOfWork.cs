using ProductApi.Domain.Entities;

namespace ProductApi.Application.Interfaces;

public interface IProductRepository : IRepository<Product>
{
    Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default);
}

public interface IItemRepository : IRepository<Item>
{
}

public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken cancellationToken = default);
}

/// <summary>
/// Coordinates commits across repositories within a single transaction boundary.
/// Repositories stage changes via Add/Update/Remove; SaveChangesAsync persists them.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    IProductRepository Products { get; }
    IItemRepository Items { get; }
    IRefreshTokenRepository RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
