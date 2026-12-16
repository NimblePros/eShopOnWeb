using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BlazorAdmin.Shared;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components.Web;
using Xunit;
using DemoUsers = BlazorShared.Authorization.Constants.DemoUsers;
using Roles = BlazorShared.Authorization.Constants.Roles;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Shared;

[Collection("BlazorAdmin components")]
public class NavMenuTests : BunitContext
{
    private readonly BunitAuthorizationContext _authorization;

    public NavMenuTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        _authorization = AddAuthorization();
    }

    [Fact]
    public async Task ExpandsCollapsedMenuGivenTogglerClicked()
    {
        var cut = Render<NavMenu>();
        Assert.True(IsMenuCollapsed(cut));

        await cut.Find("button.navbar-toggler").ClickAsync(new MouseEventArgs());

        Assert.False(IsMenuCollapsed(cut));
    }

    [Fact]
    public async Task CollapsesExpandedMenuGivenMenuClicked()
    {
        var cut = Render<NavMenu>();
        await cut.Find("button.navbar-toggler").ClickAsync(new MouseEventArgs());
        Assert.False(IsMenuCollapsed(cut));

        await Menu(cut).ClickAsync(new MouseEventArgs());

        Assert.True(IsMenuCollapsed(cut));
    }

    [Fact]
    public void ShowsOnlyHomeLinkGivenAnonymousUser()
    {
        var cut = Render<NavMenu>();

        Assert.Equal(new[] { "Home -> admin" }, Links(cut));
    }

    [Fact]
    public void ShowsAccountAndLogoutLinksButNoAdministrationLinksGivenProductManager()
    {
        SignIn(DemoUsers.PRODUCT_MANAGER, Roles.PRODUCT_MANAGERS);

        var cut = Render<NavMenu>();

        Assert.Equal(new[]
        {
            "Home -> admin",
            $"{DemoUsers.PRODUCT_MANAGER} -> manage/my-account",
            "Logout -> logout",
        }, Links(cut));
    }

    [Fact]
    public void ShowsRolesAndUsersLinksGivenAdministrator()
    {
        SignIn(DemoUsers.ADMINISTRATOR, Roles.ADMINISTRATORS);

        var cut = Render<NavMenu>();

        Assert.Equal(new[]
        {
            "Home -> admin",
            $"{DemoUsers.ADMINISTRATOR} -> manage/my-account",
            "Roles -> roles",
            "Users -> users",
            "Logout -> logout",
        }, Links(cut));
    }

    private void SignIn(string userName, params string[] roles)
    {
        _authorization.SetAuthorized(userName);
        _authorization.SetRoles(roles);
    }

    // The block holding the links, right after the top row with the brand and the toggler.
    private static AngleSharp.Dom.IElement Menu(IRenderedComponent<NavMenu> cut) =>
        cut.Find("div.top-row + div");

    // Bootstrap's "collapse" class is what hides the menu on narrow screens.
    private static bool IsMenuCollapsed(IRenderedComponent<NavMenu> cut) =>
        Menu(cut).ClassList.Contains("collapse");

    private static IEnumerable<string> Links(IRenderedComponent<NavMenu> cut) =>
        cut.FindAll("a.nav-link").Select(link => $"{link.TextContent.Trim()} -> {link.GetAttribute("href")}");
}
