using Microsoft.EntityFrameworkCore;
using ProductApi.Domain.Entities;
using ProductApi.Infrastructure.Data;
using ProductApi.Infrastructure.Data.Repositories;
using Xunit;

namespace Infrastructure.Tests.Repositories;

public class ProductRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ProductRepository _sut;

    public ProductRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _sut = new ProductRepository(_context);
    }

    [Fact]
    public async Task AddAsync_ThenSaveChanges_PersistsProduct()
    {
        // Arrange
        var product = new Product { ProductName = "Repo Test Product", CreatedBy = "tester", CreatedOn = DateTime.UtcNow };

        // Act
        await _sut.AddAsync(product);
        await _context.SaveChangesAsync();

        // Assert
        var persisted = await _context.Products.FindAsync(product.Id);
        Assert.NotNull(persisted);
        Assert.Equal("Repo Test Product", persisted!.ProductName);
    }

    [Fact]
    public async Task ExistsAsync_ReturnsFalse_ForSoftDeletedProduct()
    {
        // Arrange
        var product = new Product { ProductName = "Deleted Product", CreatedBy = "tester", CreatedOn = DateTime.UtcNow, IsDeleted = true };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var exists = await _sut.ExistsAsync(product.Id);

        // Assert
        Assert.False(exists);
    }

    [Fact]
    public async Task ExistsAsync_ReturnsTrue_ForActiveProduct()
    {
        // Arrange
        var product = new Product { ProductName = "Active Product", CreatedBy = "tester", CreatedOn = DateTime.UtcNow, IsDeleted = false };
        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Act
        var exists = await _sut.ExistsAsync(product.Id);

        // Assert
        Assert.True(exists);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenProductDoesNotExist()
    {
        // Act
        var result = await _sut.GetByIdAsync(99999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void Remove_MarksEntityForDeletion()
    {
        // Arrange
        var product = new Product { ProductName = "To Remove", CreatedBy = "tester", CreatedOn = DateTime.UtcNow };
        _context.Products.Add(product);
        _context.SaveChanges();

        // Act
        _sut.Remove(product);

        // Assert
        Assert.Equal(EntityState.Deleted, _context.Entry(product).State);
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
