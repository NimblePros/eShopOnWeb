using System.Threading.Tasks;
using BlazorAdmin.Services;
using BlazorAdmin.Shared;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Helpers;

// ToastComponent is rendered through Toast, its only component.
[Collection("BlazorAdmin components")]
public class ToastComponentTests : BunitContext
{
    public ToastComponentTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        // Registered by type so the container disposes it, and its hide countdown with it, when the test ends.
        Services.AddSingleton<ToastService>();
    }

    [Theory]
    [InlineData(ToastLevel.Info, "Info")]
    [InlineData(ToastLevel.Success, "Success")]
    [InlineData(ToastLevel.Warning, "Warning")]
    [InlineData(ToastLevel.Error, "Error")]
    public async Task ShowsToastWithLevelHeadingAndMessageGivenToastShown(ToastLevel level, string heading)
    {
        var cut = Render<Toast>();
        Assert.False(IsShown(cut));

        await cut.InvokeAsync(() => Services.GetRequiredService<ToastService>().ShowToast("Item saved.", level));

        Assert.True(IsShown(cut));
        Assert.Equal(heading, cut.Find("h5").TextContent);
        Assert.Equal("Item saved.", cut.Find("p").TextContent);
    }

    [Fact]
    public async Task IgnoresToastShownGivenToastDisposed()
    {
        Render<Toast>();
        var toastService = Services.GetRequiredService<ToastService>();
        await DisposeComponentsAsync();

        // A disposed toast still listening would re-render outside the renderer's dispatcher and throw.
        var exception = Record.Exception(() => toastService.ShowToast("Item saved.", ToastLevel.Success));

        Assert.Null(exception);
    }

    private static bool IsShown(IRenderedComponent<Toast> cut) =>
        cut.Find("div.toast").ClassList.Contains("toast-visible");
}
