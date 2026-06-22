using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ProductApi.Infrastructure.Data;

namespace API.Tests;

/// <summary>
/// Spins up the full ASP.NET Core pipeline in-memory for integration tests,
/// swapping the SQL Server DbContext registration for EF Core's InMemory
/// provider so tests don't require a running SQL Server instance.
/// Each factory instance gets its own uniquely-named in-memory database so
/// test classes don't bleed state into one another.
/// </summary>
public class ProductApiWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));

            if (descriptor is not null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabase(_databaseName);
            });

            // Ensure schema (and Identity tables) exist for the in-memory provider,
            // since Testing environment skips the real MigrateAsync() call in Program.cs.
            using var scope = services.BuildServiceProvider().CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            context.Database.EnsureCreated();
        });
    }
}
