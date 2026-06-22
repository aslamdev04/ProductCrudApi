using AutoMapper;
using Application.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;
using Moq;
using ProductApi.Application.DTOs;
using ProductApi.Application.Interfaces;
using ProductApi.Application.Mapping;
using ProductApi.Application.Services;
using ProductApi.Domain.Entities;
using ProductApi.Domain.Exceptions;
using Xunit;

namespace Application.Tests.Services;

public class ProductServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IProductRepository> _productRepoMock = new();
    private readonly Mock<IItemRepository> _itemRepoMock = new();
    private readonly IMapper _mapper;
    private readonly ProductService _sut;

    public ProductServiceTests()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();

        _unitOfWorkMock.Setup(u => u.Products).Returns(_productRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.Items).Returns(_itemRepoMock.Object);

        _sut = new ProductService(_unitOfWorkMock.Object, _mapper);
    }

    private static List<Product> BuildSampleProducts(int count)
    {
        return Enumerable.Range(1, count)
            .Select(i => new Product
            {
                Id = i,
                ProductName = $"Product {i}",
                CreatedBy = "tester",
                CreatedOn = DateTime.UtcNow,
                IsDeleted = false,
                Items = new List<Item>()
            })
            .ToList();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsPagedResult_WithCorrectTotalCount()
    {
        // Arrange
        var products = BuildSampleProducts(15).AsAsyncQueryable();
        _productRepoMock.Setup(r => r.GetQueryable(false)).Returns(products);

        var query = new ProductQueryParameters { PageNumber = 1, PageSize = 10 };

        // Act
        var result = await _sut.GetAllAsync(query);

        // Assert
        Assert.Equal(15, result.TotalCount);
        Assert.Equal(10, result.Items.Count());
        Assert.Equal(2, result.TotalPages);
    }

    [Fact]
    public async Task GetAllAsync_WithSearch_FiltersByProductName()
    {
        // Arrange
        var products = new List<Product>
        {
            new() { Id = 1, ProductName = "Red Widget", CreatedBy = "t", CreatedOn = DateTime.UtcNow, Items = new List<Item>() },
            new() { Id = 2, ProductName = "Blue Gadget", CreatedBy = "t", CreatedOn = DateTime.UtcNow, Items = new List<Item>() }
        }.AsAsyncQueryable();

        _productRepoMock.Setup(r => r.GetQueryable(false)).Returns(products);

        var query = new ProductQueryParameters { PageNumber = 1, PageSize = 10, Search = "widget" };

        // Act
        var result = await _sut.GetAllAsync(query);

        // Assert
        Assert.Single(result.Items);
        Assert.Equal("Red Widget", result.Items.First().ProductName);
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductExists_ReturnsMappedDto()
    {
        // Arrange
        var product = new Product { Id = 1, ProductName = "Test Product", CreatedBy = "t", CreatedOn = DateTime.UtcNow, Items = new List<Item>() };
        var products = new List<Product> { product }.AsAsyncQueryable();
        _productRepoMock.Setup(r => r.GetQueryable(false)).Returns(products);

        // Act
        var result = await _sut.GetByIdAsync(1);

        // Assert
        Assert.Equal(1, result.Id);
        Assert.Equal("Test Product", result.ProductName);
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        var products = new List<Product>().AsAsyncQueryable();
        _productRepoMock.Setup(r => r.GetQueryable(false)).Returns(products);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(99));
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductIsSoftDeleted_ThrowsNotFoundException()
    {
        // Arrange
        var product = new Product { Id = 1, ProductName = "Deleted", CreatedBy = "t", CreatedOn = DateTime.UtcNow, IsDeleted = true, Items = new List<Item>() };
        var products = new List<Product> { product }.AsAsyncQueryable();
        _productRepoMock.Setup(r => r.GetQueryable(false)).Returns(products);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(1));
    }

    [Fact]
    public async Task CreateAsync_AddsProductAndSavesChanges()
    {
        // Arrange
        var dto = new CreateProductDto { ProductName = "New Product" };

        // Act
        var result = await _sut.CreateAsync(dto, "tester");

        // Assert
        Assert.Equal("New Product", result.ProductName);
        Assert.Equal("tester", result.CreatedBy);
        _productRepoMock.Verify(r => r.AddAsync(It.Is<Product>(p => p.ProductName == "New Product"), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenProductExists_UpdatesFieldsAndSaves()
    {
        // Arrange
        var product = new Product { Id = 1, ProductName = "Old Name", CreatedBy = "creator", CreatedOn = DateTime.UtcNow };
        _productRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(product);

        var dto = new UpdateProductDto { ProductName = "New Name" };

        // Act
        var result = await _sut.UpdateAsync(1, dto, "editor");

        // Assert
        Assert.Equal("New Name", result.ProductName);
        Assert.Equal("editor", result.ModifiedBy);
        Assert.NotNull(result.ModifiedOn);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenProductDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        _productRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Product?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateAsync(99, new UpdateProductDto { ProductName = "X" }, "editor"));
    }

    [Fact]
    public async Task DeleteAsync_WhenProductExists_SoftDeletesProduct()
    {
        // Arrange
        var product = new Product { Id = 1, ProductName = "ToDelete", CreatedBy = "t", CreatedOn = DateTime.UtcNow, IsDeleted = false };
        _productRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(product);

        // Act
        await _sut.DeleteAsync(1);

        // Assert
        Assert.True(product.IsDeleted);
        _productRepoMock.Verify(r => r.Update(product), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenProductDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        _productRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Product?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.DeleteAsync(99));
    }

    [Fact]
    public async Task GetItemsForProductAsync_WhenProductDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        _productRepoMock.Setup(r => r.ExistsAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetItemsForProductAsync(99));
    }

    [Fact]
    public async Task GetItemsForProductAsync_WhenProductExists_ReturnsItems()
    {
        // Arrange
        _productRepoMock.Setup(r => r.ExistsAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var items = new List<Item>
        {
            new() { Id = 1, ProductId = 1, Quantity = 5 },
            new() { Id = 2, ProductId = 1, Quantity = 10 }
        }.AsAsyncQueryable();

        _itemRepoMock.Setup(r => r.GetQueryable(false)).Returns(items);

        // Act
        var result = await _sut.GetItemsForProductAsync(1);

        // Assert
        Assert.Equal(2, result.Count);
    }
}
