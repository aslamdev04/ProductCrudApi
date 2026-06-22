using AutoMapper;
using Moq;
using ProductApi.Application.DTOs;
using ProductApi.Application.Interfaces;
using ProductApi.Application.Mapping;
using ProductApi.Application.Services;
using ProductApi.Domain.Entities;
using ProductApi.Domain.Exceptions;
using Xunit;

namespace Application.Tests.Services;

public class ItemServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IItemRepository> _itemRepoMock = new();
    private readonly Mock<IProductRepository> _productRepoMock = new();
    private readonly IMapper _mapper;
    private readonly ItemService _sut;

    public ItemServiceTests()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();

        _unitOfWorkMock.Setup(u => u.Items).Returns(_itemRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.Products).Returns(_productRepoMock.Object);

        _sut = new ItemService(_unitOfWorkMock.Object, _mapper);
    }

    [Fact]
    public async Task GetByIdAsync_WhenItemExists_ReturnsMappedDto()
    {
        // Arrange
        var item = new Item { Id = 1, ProductId = 10, Quantity = 5 };
        _itemRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        // Act
        var result = await _sut.GetByIdAsync(1);

        // Assert
        Assert.Equal(1, result.Id);
        Assert.Equal(10, result.ProductId);
        Assert.Equal(5, result.Quantity);
    }

    [Fact]
    public async Task GetByIdAsync_WhenItemDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        _itemRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Item?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(99));
    }

    [Fact]
    public async Task CreateAsync_WhenProductExists_CreatesItemAndSaves()
    {
        // Arrange
        _productRepoMock.Setup(r => r.ExistsAsync(10, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var dto = new CreateItemDto { ProductId = 10, Quantity = 3 };

        // Act
        var result = await _sut.CreateAsync(dto);

        // Assert
        Assert.Equal(10, result.ProductId);
        Assert.Equal(3, result.Quantity);
        _itemRepoMock.Verify(r => r.AddAsync(It.Is<Item>(i => i.ProductId == 10 && i.Quantity == 3), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenProductDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        _productRepoMock.Setup(r => r.ExistsAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var dto = new CreateItemDto { ProductId = 999, Quantity = 3 };

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.CreateAsync(dto));
        _itemRepoMock.Verify(r => r.AddAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenItemExists_UpdatesQuantity()
    {
        // Arrange
        var item = new Item { Id = 1, ProductId = 10, Quantity = 5 };
        _itemRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        var dto = new UpdateItemDto { Quantity = 99 };

        // Act
        var result = await _sut.UpdateAsync(1, dto);

        // Assert
        Assert.Equal(99, result.Quantity);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenItemDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        _itemRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Item?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateAsync(99, new UpdateItemDto { Quantity = 1 }));
    }

    [Fact]
    public async Task DeleteAsync_WhenItemExists_RemovesItem()
    {
        // Arrange
        var item = new Item { Id = 1, ProductId = 10, Quantity = 5 };
        _itemRepoMock.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        // Act
        await _sut.DeleteAsync(1);

        // Assert
        _itemRepoMock.Verify(r => r.Remove(item), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenItemDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        _itemRepoMock.Setup(r => r.GetByIdAsync(99, It.IsAny<CancellationToken>())).ReturnsAsync((Item?)null);

        // Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.DeleteAsync(99));
    }
}
