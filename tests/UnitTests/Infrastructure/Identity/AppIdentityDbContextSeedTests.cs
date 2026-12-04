using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.eShopWeb.ApplicationCore;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using DemoUsers = BlazorShared.Authorization.Constants.DemoUsers;
using Roles = BlazorShared.Authorization.Constants.Roles;

namespace Microsoft.eShopWeb.UnitTests.Infrastructure.Identity;

public sealed class AppIdentityDbContextSeedTests : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    public AppIdentityDbContextSeedTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppIdentityDbContext>(options =>
            options.UseInMemoryDatabase($"{nameof(AppIdentityDbContextSeedTests)}-{Guid.NewGuid()}"));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppIdentityDbContext>();
        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateScope();
    }

    private UserManager<ApplicationUser> UserManager => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    private RoleManager<IdentityRole> RoleManager => _scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    [Fact]
    public async Task CreatesRolesButNoUsersWhenDemoUsersAreDisabled()
    {
        await SeedAsync(seedDemoUsers: false);

        Assert.True(await RoleManager.RoleExistsAsync(Roles.ADMINISTRATORS));
        Assert.True(await RoleManager.RoleExistsAsync(Roles.PRODUCT_MANAGERS));
        Assert.Empty(UserManager.Users);
    }

    [Fact]
    public async Task CreatesDemoUsersWithRolesWhenEnabled()
    {
        await SeedAsync(seedDemoUsers: true);

        var demoUser = await UserManager.FindByNameAsync(DemoUsers.DEMO_USER);
        var productManager = await UserManager.FindByNameAsync(DemoUsers.PRODUCT_MANAGER);
        var admin = await UserManager.FindByNameAsync(AuthorizationConstants.DEFAULT_ADMIN_USERNAME);

        Assert.NotNull(demoUser);
        Assert.Empty(await UserManager.GetRolesAsync(demoUser));
        Assert.True(await UserManager.CheckPasswordAsync(demoUser, AuthorizationConstants.DEFAULT_PASSWORD));

        Assert.NotNull(productManager);
        Assert.Equal([Roles.PRODUCT_MANAGERS], await UserManager.GetRolesAsync(productManager));

        Assert.NotNull(admin);
        Assert.Equal([Roles.ADMINISTRATORS], await UserManager.GetRolesAsync(admin));
    }

    [Fact]
    public async Task IsSafeToRunMoreThanOnce()
    {
        await SeedAsync(seedDemoUsers: true);
        await SeedAsync(seedDemoUsers: true);

        Assert.Equal(2, RoleManager.Roles.Count());
        Assert.Equal(3, UserManager.Users.Count());
        var admin = await UserManager.FindByNameAsync(AuthorizationConstants.DEFAULT_ADMIN_USERNAME);
        Assert.NotNull(admin);
        Assert.Equal([Roles.ADMINISTRATORS], await UserManager.GetRolesAsync(admin));
    }

    private Task SeedAsync(bool seedDemoUsers) =>
        AppIdentityDbContextSeed.SeedAsync(
            _scope.ServiceProvider.GetRequiredService<AppIdentityDbContext>(),
            UserManager,
            RoleManager,
            seedDemoUsers);

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }
}
