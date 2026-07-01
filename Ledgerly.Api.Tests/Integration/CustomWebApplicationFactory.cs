using Ledgerly.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ledgerly.Api.Tests.Integration;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"LedgerlyTestDb-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "integration-test-signing-key-do-not-use-in-production-0123456789",
                ["Jwt:Issuer"] = "Ledgerly.Api.Tests",
                ["Jwt:Audience"] = "Ledgerly.Client.Tests",
                ["Jwt:ExpiryMinutes"] = "60"
            });
        });

        builder.ConfigureServices(services =>
        {
            // AddDbContext accumulates configuration actions per-context-type rather than
            // replacing them, so the SqlServer registration from Program.cs must be removed
            // (both the built options and the underlying configuration actions) before adding
            // the InMemory provider for tests - otherwise both providers end up on the same
            // DbContextOptions and EF Core throws.
            services.RemoveAll<DbContextOptions<LedgerlyDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<LedgerlyDbContext>>();
            services.RemoveAll<LedgerlyDbContext>();

            services.AddDbContext<LedgerlyDbContext>(options => options.UseInMemoryDatabase(_databaseName));

            using var scope = services.BuildServiceProvider().CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<LedgerlyDbContext>();
            db.Database.EnsureCreated();
        });
    }
}
