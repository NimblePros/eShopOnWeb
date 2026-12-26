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
public class CreateTests : BunitContext
{
    private readonly IRoleManagementService _roleService = Substitute.For<IRoleManagementService>();

    public CreateTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        _roleService.Create(Arg.Any<CreateRoleRequestModel>()).Returns(new CreateRoleResponseModel
        {
            Role = new Role { Id = "role-3", Name = "Auditors" },
        });
        Services.AddSingleton(_roleService);
    }

    [Fact]
    public async Task CreatesRoleWithEnteredNameRaisesOnSaveClickAndHidesDialogGivenValidName()
    {
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());
        Assert.True(IsDialogShown(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);

        await cut.Find("input").ChangeAsync("Auditors");
        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _roleService.Received(1).Create(Arg.Is<CreateRoleRequestModel>(request => request.Name == "Auditors"));
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Fact]
    public async Task ShowsRequiredMessageAndDoesNotCreateGivenEmptyName()
    {
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        Assert.Equal(new[] { "The Name field is required" },
            cut.FindAll(".validation-message").Select(message => message.TextContent.Trim()));
        _ = _roleService.DidNotReceive().Create(Arg.Any<CreateRoleRequestModel>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogShown(cut));
    }

    [Fact]
    public async Task KeepsDialogOpenWithoutRaisingOnSaveClickGivenServiceReturnsNoRole()
    {
        _roleService.Create(Arg.Any<CreateRoleRequestModel>()).Returns((CreateRoleResponseModel?)null);
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());
        await cut.Find("input").ChangeAsync("Auditors");

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _roleService.Received(1).Create(Arg.Any<CreateRoleRequestModel>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogShown(cut));
        Assert.Equal("Auditors", cut.Find("input").GetAttribute("value"));
        JSInterop.VerifyNotInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Theory]
    [InlineData("Cancel")]
    [InlineData("×")]
    public async Task HidesDialogWithoutCreatingGivenCancelButtonClicked(string buttonText)
    {
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());
        await cut.Find("input").ChangeAsync("Auditors");

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        _ = _roleService.DidNotReceive().Create(Arg.Any<CreateRoleRequestModel>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Fact]
    public async Task ShowsEmptyNameGivenReopenedAfterRoleCreated()
    {
        var cut = RenderCreate();
        await cut.InvokeAsync(() => cut.Instance.Open());
        await cut.Find("input").ChangeAsync("Auditors");
        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        await cut.InvokeAsync(() => cut.Instance.Open());

        Assert.True(IsDialogShown(cut));
        Assert.True(string.IsNullOrEmpty(cut.Find("input").GetAttribute("value")));
    }

    private IRenderedComponent<Create> RenderCreate(Action? onSaveClick = null) =>
        Render<Create>(parameters => parameters
            .Add(p => p.OnSaveClick, onSaveClick ?? (() => { })));
}
