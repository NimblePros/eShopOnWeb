using System.Threading.Tasks;
using BlazorAdmin.Shared;
using Bunit;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Helpers;

// RefreshBroadcast is internal: it is driven through the components listening to it (NavMenu is one).
[Collection("BlazorAdmin components")]
public class RefreshBroadcastTests : BunitContext
{
    public RefreshBroadcastTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        AddAuthorization();
    }

    [Fact]
    public async Task ReRendersEveryRenderedComponentGivenOneComponentRequestsRefresh()
    {
        var requester = Render<NavMenu>();
        var other = Render<NavMenu>();
        // RenderCount also counts the renders of child components: compare before and after.
        var requesterRenders = requester.RenderCount;
        var otherRenders = other.RenderCount;

        await requester.InvokeAsync(() => requester.Instance.CallRequestRefresh());

        Assert.True(requester.RenderCount > requesterRenders);
        Assert.True(other.RenderCount > otherRenders);
    }

    [Fact]
    public async Task IgnoresRefreshRequestGivenEveryComponentDisposed()
    {
        var navMenu = Render<NavMenu>().Instance;
        await DisposeComponentsAsync();

        // Nobody listens any more: a component still listening would re-render outside the renderer's dispatcher and throw.
        var exception = Record.Exception(() => navMenu.CallRequestRefresh());

        Assert.Null(exception);
    }
}
