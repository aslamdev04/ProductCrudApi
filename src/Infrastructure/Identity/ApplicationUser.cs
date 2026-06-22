using Microsoft.AspNetCore.Identity;

namespace ProductApi.Infrastructure.Identity;

/// <summary>
/// Extends ASP.NET Core Identity's user model. Lives in Infrastructure since
/// it's tightly coupled to the Identity framework's persistence concerns;
/// the Application layer only ever depends on it through ITokenService/IAuthService.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
