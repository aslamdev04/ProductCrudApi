using System.Net;
using System.Net.Http.Json;
using ProductApi.Application.DTOs;
using Xunit;

namespace API.Tests.Controllers;

[Collection("Sequential")]
public class AuthControllerTests : IClassFixture<ProductApiWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthControllerTests(ProductApiWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Register_WithValidPayload_ReturnsTokenPair()
    {
        // Arrange
        var dto = new RegisterDto { Email = $"new{Guid.NewGuid():N}@example.com", Password = "ValidPass123" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", dto);

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<AuthResultDto>();
        Assert.False(string.IsNullOrEmpty(result!.AccessToken));
        Assert.False(string.IsNullOrEmpty(result.RefreshToken));
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ReturnsBadRequest()
    {
        // Arrange
        var email = $"dupe{Guid.NewGuid():N}@example.com";
        var dto = new RegisterDto { Email = email, Password = "ValidPass123" };
        await _client.PostAsJsonAsync("/api/v1/auth/register", dto);

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", dto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithWeakPassword_ReturnsBadRequest()
    {
        // Arrange
        var dto = new RegisterDto { Email = $"weak{Guid.NewGuid():N}@example.com", Password = "weak" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/register", dto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsTokenPair()
    {
        // Arrange
        var email = $"login{Guid.NewGuid():N}@example.com";
        var password = "ValidPass123";
        await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterDto { Email = email, Password = password });

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginDto { Email = email, Password = password });

        // Assert
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<AuthResultDto>();
        Assert.False(string.IsNullOrEmpty(result!.AccessToken));
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsBadRequest()
    {
        // Arrange
        var email = $"wrongpw{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterDto { Email = email, Password = "ValidPass123" });

        // Act
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login", new LoginDto { Email = email, Password = "WrongPassword123" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithValidTokenPair_ReturnsNewTokenPair()
    {
        // Arrange
        var email = $"refresh{Guid.NewGuid():N}@example.com";
        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterDto { Email = email, Password = "ValidPass123" });
        var initialAuth = await registerResponse.Content.ReadFromJsonAsync<AuthResultDto>();

        // Act
        var refreshResponse = await _client.PostAsJsonAsync("/api/v1/auth/refresh", new RefreshRequestDto
        {
            AccessToken = initialAuth!.AccessToken,
            RefreshToken = initialAuth.RefreshToken
        });

        // Assert
        refreshResponse.EnsureSuccessStatusCode();
        var newAuth = await refreshResponse.Content.ReadFromJsonAsync<AuthResultDto>();
        Assert.NotEqual(initialAuth.RefreshToken, newAuth!.RefreshToken);
    }

    [Fact]
    public async Task Refresh_WithReusedRefreshToken_ReturnsBadRequest()
    {
        // Arrange: rotation means a refresh token can only be used once.
        var email = $"reuse{Guid.NewGuid():N}@example.com";
        var registerResponse = await _client.PostAsJsonAsync("/api/v1/auth/register", new RegisterDto { Email = email, Password = "ValidPass123" });
        var initialAuth = await registerResponse.Content.ReadFromJsonAsync<AuthResultDto>();

        var refreshDto = new RefreshRequestDto { AccessToken = initialAuth!.AccessToken, RefreshToken = initialAuth.RefreshToken };
        await _client.PostAsJsonAsync("/api/v1/auth/refresh", refreshDto);

        // Act: attempt to reuse the same (now-revoked) refresh token
        var secondAttempt = await _client.PostAsJsonAsync("/api/v1/auth/refresh", refreshDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, secondAttempt.StatusCode);
    }
}
