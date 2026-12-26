using System;
using System.Linq;
using System.Threading.Tasks;
using BlazorAdmin.Interfaces;
using BlazorAdmin.JavaScript;
using BlazorAdmin.Pages.RolePage;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;
using static Microsoft.eShopWeb.UnitTests.BlazorAdmin.ComponentTestHelpers;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Pages.RolePage;

[Collection("BlazorAdmin components")]
public class DeleteUserFromRoleTests : BunitContext
{
    private readonly IRoleManagementService _roleService = Substitute.For<IRoleManagementService>();

    public DeleteUserFromRoleTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        Services.AddSingleton(_roleService);
    }

    [Fact]
    public async Task ShowsUserAndRoleToRemoveGivenOpened()
    {
        var cut = RenderDeleteUserFromRole();

        await cut.InvokeAsync(() => cut.Instance.Open("user-jane", "jane@eshop.test", "Auditors", "role-1"));

        Assert.True(IsDialogShown(cut));
        Assert.Equal("Are you sure you want to REMOVE jane@eshop.test from Auditors?", NormalizeSpaces(cut.Find("p").TextContent));
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);
    }

    [Fact]
    public async Task RemovesUserFromRoleRaisesOnSaveClickAndHidesDialogGivenDeleteClicked()
    {
        var saved = 0;
        var cut = RenderDeleteUserFromRole(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("user-jane", "jane@eshop.test", "Auditors", "role-1"));

        await Button(cut, "Delete").ClickAsync(new MouseEventArgs());

        _ = _roleService.Received(1).DeleteUserFromRole("user-jane", "role-1");
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Theory]
    [InlineData("Cancel")]
    [InlineData("×")]
    public async Task HidesDialogWithoutRemovingGivenCancelButtonClicked(string buttonText)
    {
        var saved = 0;
        var cut = RenderDeleteUserFromRole(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("user-jane", "jane@eshop.test", "Auditors", "role-1"));

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        _ = _roleService.DidNotReceive().DeleteUserFromRole(Arg.Any<string>(), Arg.Any<string>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    private IRenderedComponent<DeleteUserFromRole> RenderDeleteUserFromRole(Action? onSaveClick = null) =>
        Render<DeleteUserFromRole>(parameters => parameters
            .Add(p => p.OnSaveClick, onSaveClick ?? (() => { })));
}
