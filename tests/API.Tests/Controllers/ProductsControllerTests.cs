using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ProductApi.Application.DTOs;
using Xunit;

namespace API.Tests.Controllers;

[Collection("Sequential")]
public class ProductsControllerTests : IClassFixture<ProductApiWebApplicationFactory>
{
    private readonly ProductApiWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ProductsControllerTests(ProductApiWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<string> GetAccessTokenAsync()
    {
        var email = $"user{Guid.NewGuid():N}@example.com";

        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterDto
        {
            Email = email,
            Password = "ValidPass123"
        });

        registerResponse.EnsureSuccessStatusCode();
        var auth = await registerResponse.Content.ReadFromJsonAsync<AuthResultDto>();
        return auth!.AccessToken;
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithEmptyPagedResult_WhenNoProductsExist()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/products");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithoutAuth_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/products", new CreateProductDto { ProductName = "Unauthorized Product" });

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithAuth_ReturnsCreatedWithLocationHeader()
    {
        // Arrange
        var token = await GetAccessTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/products", new CreateProductDto { ProductName = "Integration Test Product" });

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<ProductDto>();
        Assert.NotNull(created);
        Assert.Equal("Integration Test Product", created!.ProductName);
        Assert.NotNull(response.Headers.Location);
    }

    [Fact]
    public async Task Create_WithInvalidPayload_ReturnsBadRequest()
    {
        // Arrange
        var token = await GetAccessTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/products", new CreateProductDto { ProductName = "" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WhenProductDoesNotExist_ReturnsNotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/v1/products/999999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task FullCrudLifecycle_CreateReadUpdateDelete_WorksEndToEnd()
    {
        // Arrange
        var token = await GetAccessTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Create
        var createResponse = await _client.PostAsJsonAsync("/api/v1/products", new CreateProductDto { ProductName = "Lifecycle Product" });
        createResponse.EnsureSuccessStatusCode();
        var created = await createResponse.Content.ReadFromJsonAsync<ProductDto>();

        // Read
        var getResponse = await _client.GetAsync($"/api/v1/products/{created!.Id}");
        getResponse.EnsureSuccessStatusCode();

        // Update
        var updateResponse = await _client.PutAsJsonAsync($"/api/v1/products/{created.Id}", new UpdateProductDto { ProductName = "Updated Name" });
        updateResponse.EnsureSuccessStatusCode();
        var updated = await updateResponse.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal("Updated Name", updated!.ProductName);

        // Delete
        var deleteResponse = await _client.DeleteAsync($"/api/v1/products/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Confirm it's gone (soft-deleted products are excluded from reads)
        var getAfterDeleteResponse = await _client.GetAsync($"/api/v1/products/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getAfterDeleteResponse.StatusCode);
    }
}
