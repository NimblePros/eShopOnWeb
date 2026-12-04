using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Roles = BlazorShared.Authorization.Constants.Roles;

namespace Microsoft.eShopWeb.IntegrationTests.Identity.AppIdentityDbContextSeedTests;

public class SeedAsyncOnSqlServer(SqlServerFixture sqlServer)
{
    [Fact]
    public async Task MigratesAndSeedsRolesInAnEmptyDatabase()
    {
        // This is the app's startup path: on SQL Server, SeedAsync applies migrations first.
        var cancellationToken = TestContext.Current.CancellationToken;
        await using var context = await sqlServer.CreateIdentityContext();
        await using var provider = BuildIdentityServices(context);
        await using var scope = provider.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await AppIdentityDbContextSeed.SeedAsync(context, userManager, roleManager, seedDemoUsers: false);

        Assert.Empty(await context.Database.GetPendingMigrationsAsync(cancellationToken));
        Assert.True(await roleManager.RoleExistsAsync(Roles.ADMINISTRATORS));
        Assert.True(await roleManager.RoleExistsAsync(Roles.PRODUCT_MANAGERS));
        Assert.Equal(0, await context.Users.CountAsync(cancellationToken));
    }

    private static ServiceProvider BuildIdentityServices(AppIdentityDbContext context)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        // Share the seeded context so the managers read the database SeedAsync migrated.
        services.AddSingleton(context);
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppIdentityDbContext>();
        return services.BuildServiceProvider();
    }
}
