using System;
using System.Linq;
using System.Threading.Tasks;
using BlazorAdmin.Interfaces;
using BlazorAdmin.JavaScript;
using BlazorAdmin.Pages.UserPage;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;
using static Microsoft.eShopWeb.UnitTests.BlazorAdmin.ComponentTestHelpers;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Pages.UserPage;

[Collection("BlazorAdmin components")]
public class DeleteTests : BunitContext
{
    private readonly IUserManagementService _userService = Substitute.For<IUserManagementService>();

    public DeleteTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        Services.AddSingleton(_userService);
    }

    [Fact]
    public async Task ShowsUserToDeleteGivenOpened()
    {
        var cut = RenderDelete();
        Assert.True(IsDialogHidden(cut));

        await cut.InvokeAsync(() => cut.Instance.Open("user-3", "jane@eshop.test"));

        Assert.True(IsDialogShown(cut));
        Assert.Equal("Delete jane@eshop.test", cut.Find("h5").TextContent.Trim());
        Assert.Equal("Are you sure you want to DELETE this user: jane@eshop.test?", NormalizeSpaces(cut.Find("p").TextContent));
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);
    }

    [Fact]
    public async Task DeletesOpenedUserRaisesOnSaveClickAndHidesDialogGivenDeleteClicked()
    {
        var saved = 0;
        var cut = RenderDelete(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("user-3", "jane@eshop.test"));

        await Button(cut, "Delete").ClickAsync(new MouseEventArgs());

        _ = _userService.Received(1).Delete("user-3");
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Theory]
    [InlineData("Cancel")]
    [InlineData("×")]
    public async Task HidesDialogWithoutDeletingGivenCancelButtonClicked(string buttonText)
    {
        var saved = 0;
        var cut = RenderDelete(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("user-3", "jane@eshop.test"));

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        _ = _userService.DidNotReceive().Delete(Arg.Any<string>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    private IRenderedComponent<Delete> RenderDelete(Action? onSaveClick = null) =>
        Render<Delete>(parameters => parameters
            .Add(p => p.OnSaveClick, onSaveClick ?? (() => { })));
}
