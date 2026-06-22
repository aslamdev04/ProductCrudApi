namespace ProductApi.Domain.Entities;

/// <summary>
/// Application user used for authentication. Kept intentionally minimal;
/// ASP.NET Core Identity augments this with login/security fields via IdentityUser.
/// </summary>
public class RefreshToken
{
    public int Id { get; set; }

    public string Token { get; set; } = string.Empty;

    public string UserId { get; set; } = string.Empty;

    public DateTime ExpiresOn { get; set; }

    public DateTime CreatedOn { get; set; }

    public bool IsRevoked { get; set; }

    public bool IsExpired => DateTime.UtcNow >= ExpiresOn;

    public bool IsActive => !IsRevoked && !IsExpired;
}
