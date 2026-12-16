using BlazorAdmin.JavaScript;
using BlazorAdmin.Services;
using BlazorAdmin.Shared;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using DemoUsers = BlazorShared.Authorization.Constants.DemoUsers;
using Roles = BlazorShared.Authorization.Constants.Roles;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Shared;

[Collection("BlazorAdmin components")]
public class MainLayoutTests : BunitContext
{
    private readonly BunitAuthorizationContext _authorization;

    public MainLayoutTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        Services.AddSingleton<ToastService>();
        _authorization = AddAuthorization();
    }

    [Theory]
    [InlineData(DemoUsers.ADMINISTRATOR, Roles.ADMINISTRATORS)]
    [InlineData(DemoUsers.PRODUCT_MANAGER, Roles.PRODUCT_MANAGERS)]
    public void ShowsNavigationMenuAndPageGivenAdminPortalRole(string userName, string role)
    {
        SignIn(userName, role);

        var cut = RenderLayout();

        Assert.Single(cut.FindComponents<NavMenu>());
        Assert.Equal("Catalog items", cut.Find("div.content h1").TextContent);
    }

    [Fact]
    public void ShowsPageWithoutNavigationMenuGivenUserWithoutAdminPortalRole()
    {
        SignIn(DemoUsers.DEMO_USER);

        var cut = RenderLayout();

        Assert.Empty(cut.FindComponents<NavMenu>());
        Assert.Equal("Catalog items", cut.Find("div.content h1").TextContent);
    }

    [Fact]
    public void RefreshesComponentsOnScreenWithoutLeavingAdminGivenSignedInUserFirstRender()
    {
        SignIn(DemoUsers.ADMINISTRATOR, Roles.ADMINISTRATORS);
        // A component already on screen, outside the layout: only a refresh request re-renders it.
        var onScreen = Render<NavMenu>();
        var rendersBeforeLayout = onScreen.RenderCount;

        RenderLayout();

        // The refresh the layout requests once it has read the signed-in user.
        onScreen.WaitForAssertion(() => Assert.True(onScreen.RenderCount > rendersBeforeLayout));
        JSInterop.VerifyNotInvoke(JSInteropConstants.RouteOutside);
    }

    private void SignIn(string userName, params string[] roles)
    {
        _authorization.SetAuthorized(userName);
        _authorization.SetRoles(roles);
    }

    private IRenderedComponent<MainLayout> RenderLayout() =>
        Render<MainLayout>(parameters => parameters
            .Add(p => p.Body, "<h1>Catalog items</h1>"));
}
