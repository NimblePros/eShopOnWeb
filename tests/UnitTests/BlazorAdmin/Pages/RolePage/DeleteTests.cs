using System;
using System.Linq;
using System.Threading.Tasks;
using BlazorAdmin.Interfaces;
using BlazorAdmin.JavaScript;
using BlazorAdmin.Models;
using BlazorAdmin.Pages.RolePage;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;
using static Microsoft.eShopWeb.UnitTests.BlazorAdmin.ComponentTestHelpers;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Pages.RolePage;

[Collection("BlazorAdmin components")]
public class DeleteTests : BunitContext
{
    private readonly IRoleManagementService _roleService = Substitute.For<IRoleManagementService>();

    public DeleteTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        _roleService.GetById("role-1").Returns(new GetByIdRoleResponseModel
        {
            Role = new Role { Id = "role-1", Name = "Auditors" },
        });
        Services.AddSingleton(_roleService);
    }

    [Fact]
    public async Task ShowsRoleToDeleteGivenOpened()
    {
        var cut = RenderDelete();

        await cut.InvokeAsync(() => cut.Instance.Open("role-1"));

        Assert.True(IsDialogShown(cut));
        Assert.Equal("Delete Auditors", cut.Find("h5").TextContent.Trim());
        Assert.Equal("Are you sure you want to DELETE the Auditors role?", NormalizeSpaces(cut.Find("p").TextContent));
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);
    }

    [Fact]
    public async Task DeletesRoleRaisesOnSaveClickAndHidesDialogGivenDeleteClicked()
    {
        var saved = 0;
        var cut = RenderDelete(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("role-1"));

        await Button(cut, "Delete").ClickAsync(new MouseEventArgs());

        _ = _roleService.Received(1).Delete("role-1");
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
        await cut.InvokeAsync(() => cut.Instance.Open("role-1"));

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        _ = _roleService.DidNotReceive().Delete(Arg.Any<string>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    private IRenderedComponent<Delete> RenderDelete(Action? onSaveClick = null) =>
        Render<Delete>(parameters => parameters
            .Add(p => p.OnSaveClick, onSaveClick ?? (() => { })));
}
