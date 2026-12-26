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
public class EditTests : BunitContext
{
    private readonly IRoleManagementService _roleService = Substitute.For<IRoleManagementService>();

    public EditTests()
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
    public async Task ShowsRoleToEditGivenOpened()
    {
        var cut = RenderEdit();

        await cut.InvokeAsync(() => cut.Instance.Open("role-1"));

        Assert.True(IsDialogShown(cut));
        Assert.Equal("Edit Auditors", cut.Find("h5").TextContent.Trim());
        Assert.Equal("Auditors", cut.Find("input").GetAttribute("value"));
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);
    }

    [Fact]
    public async Task SavesRoleWithEnteredNameRaisesOnSaveClickAndHidesDialogGivenFormSubmitted()
    {
        var saved = 0;
        var cut = RenderEdit(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("role-1"));

        await cut.Find("input").ChangeAsync("Internal Auditors");
        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _roleService.Received(1).Edit(Arg.Is<Role>(role => role.Id == "role-1" && role.Name == "Internal Auditors"));
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Theory]
    [InlineData("Cancel")]
    [InlineData("×")]
    public async Task HidesDialogWithoutSavingGivenCancelButtonClicked(string buttonText)
    {
        var saved = 0;
        var cut = RenderEdit(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("role-1"));
        await cut.Find("input").ChangeAsync("Internal Auditors");

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        _ = _roleService.DidNotReceive().Edit(Arg.Any<Role>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    private IRenderedComponent<Edit> RenderEdit(Action? onSaveClick = null) =>
        Render<Edit>(parameters => parameters
            .Add(p => p.OnSaveClick, onSaveClick ?? (() => { })));
}
