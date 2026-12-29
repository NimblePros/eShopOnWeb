using System.Threading.Tasks;
using BlazorAdmin.Services;
using BlazorAdmin.Shared;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using DemoUsers = BlazorShared.Authorization.Constants.DemoUsers;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Helpers;

// BlazorLayoutComponent is rendered through MainLayout, its only layout.
[Collection("BlazorAdmin components")]
public class BlazorLayoutComponentTests : BunitContext
{
    public BlazorLayoutComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        Services.AddSingleton<ToastService>();
        // A signed-in user without an admin portal role: the layout holds no listening NavMenu of its own,
        // so a new render of the layout can only come from the layout itself.
        AddAuthorization().SetAuthorized(DemoUsers.DEMO_USER);
    }

    [Fact]
    public async Task ReRendersLayoutGivenPageComponentRequestsRefresh()
    {
        var cut = RenderLayout();
        var page = Render<NavMenu>();
        // RenderCount also counts the renders of child components: compare before and after.
        var layoutRenders = cut.RenderCount;

        await page.InvokeAsync(() => page.Instance.CallRequestRefresh());

        Assert.True(cut.RenderCount > layoutRenders);
    }

    [Fact]
    public async Task IgnoresRefreshRequestGivenLayoutDisposed()
    {
        var layout = RenderLayout().Instance;
        await DisposeComponentsAsync();

        // A disposed layout still listening would re-render outside the renderer's dispatcher and throw.
        var exception = Record.Exception(() => layout.CallRequestRefresh());

        Assert.Null(exception);
    }

    private IRenderedComponent<MainLayout> RenderLayout() =>
        Render<MainLayout>(parameters => parameters
            .Add(p => p.Body, "<h1>Catalog items</h1>"));
}
