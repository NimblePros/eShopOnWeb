using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BlazorAdmin.Interfaces;
using BlazorAdmin.JavaScript;
using BlazorAdmin.Models;
using BlazorAdmin.Pages.UserPage;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;
using static Microsoft.eShopWeb.UnitTests.BlazorAdmin.ComponentTestHelpers;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Pages.UserPage;

[Collection("BlazorAdmin components")]
public class CreateTests : BunitContext
{
    private readonly IUserManagementService _userService = Substitute.For<IUserManagementService>();
    private readonly IRoleManagementService _roleService = Substitute.For<IRoleManagementService>();

    public CreateTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        _roleService.List().Returns(new RoleListResponseModel
        {
            Roles = new List<Role>
            {
                new() { Id = "role-1", Name = "Auditors" },
                new() { Id = "role-2", Name = "Product Managers" },
            },
        });
        _userService.Create(Arg.Any<CreateUserRequestModel>()).Returns(new CreateUserResponseModel { UserId = "user-9" });
        Services.AddSingleton(_userService);
        Services.AddSingleton(_roleService);
    }

    [Fact]
    public async Task ShowsEmptyFormWithOneChoicePerRoleGivenOpened()
    {
        var cut = RenderCreate();
        Assert.True(IsDialogHidden(cut));

        await cut.InvokeAsync(() => cut.Instance.Open());

        Assert.True(IsDialogShown(cut));
        Assert.True(string.IsNullOrEmpty(cut.Find("#UserName").GetAttribute("value")));
        Assert.True(string.IsNullOrEmpty(cut.Find("#Email").GetAttribute("value")));
        Assert.Equal(2, RoleCheckboxes(cut).Count);
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);
    }

    [Fact]
    public async Task CreatesUserWithEnteredValuesAndAddsCheckedRolesGivenValidForm()
    {
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());
        await cut.Find("#UserName").ChangeAsync("jane@eshop.test");
        await cut.Find("#Email").ChangeAsync("jane@eshop.test");
        await cut.Find("#PhoneNumber").ChangeAsync("555-0100");
        await RoleCheckboxes(cut)[0].ChangeAsync(true);
        await RoleCheckboxes(cut)[1].ChangeAsync(true);
        await RoleCheckboxes(cut)[0].ChangeAsync(false);

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _userService.Received(1).Create(Arg.Is<CreateUserRequestModel>(request =>
            request.User.UserName == "jane@eshop.test"
            && request.User.Email == "jane@eshop.test"
            && request.User.PhoneNumber == "555-0100"));
        _ = _userService.Received(1).SaveRolesForUser(Arg.Is<SaveRolesForUserRequestModel>(request =>
            request.UserId == "user-9"
            && request.RolesToAdd.SequenceEqual(new[] { "Product Managers" })
            && request.RolesToRemove.Count == 0));
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Fact]
    public async Task CreatesUserWithoutSavingRolesGivenNoRoleChecked()
    {
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());
        await cut.Find("#UserName").ChangeAsync("jane@eshop.test");
        await cut.Find("#Email").ChangeAsync("jane@eshop.test");

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _userService.Received(1).Create(Arg.Is<CreateUserRequestModel>(request => request.User.Email == "jane@eshop.test"));
        _ = _userService.DidNotReceive().SaveRolesForUser(Arg.Any<SaveRolesForUserRequestModel>());
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
    }

    [Fact]
    public async Task ShowsRequiredMessagesAndDoesNotCreateGivenEmptyForm()
    {
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        Assert.Equal(new[] { "The UserName field is required." }, MessagesFor(cut, "UserName"));
        Assert.Equal(new[] { "The Email field is required." }, MessagesFor(cut, "Email"));
        _ = _userService.DidNotReceive().Create(Arg.Any<CreateUserRequestModel>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogShown(cut));
    }

    [Fact]
    public async Task ShowsFormatMessagesAndDoesNotCreateGivenMalformedUserNameAndEmail()
    {
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());
        await cut.Find("#UserName").ChangeAsync("jane");
        await cut.Find("#Email").ChangeAsync("jane-at-eshop");

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        Assert.Equal(new[] { "Invalid UserName." }, MessagesFor(cut, "UserName"));
        Assert.Equal(new[] { "Invalid email address format." }, MessagesFor(cut, "Email"));
        _ = _userService.DidNotReceive().Create(Arg.Any<CreateUserRequestModel>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogShown(cut));
    }

    [Fact]
    public async Task KeepsDialogOpenWithoutSavingRolesGivenServiceReturnsNoUser()
    {
        _userService.Create(Arg.Any<CreateUserRequestModel>()).Returns((CreateUserResponseModel?)null);
        var saved = 0;
        var cut = RenderCreate(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open());
        await cut.Find("#UserName").ChangeAsync("jane@eshop.test");
        await cut.Find("#Email").ChangeAsync("jane@eshop.test");
        await RoleCheckboxes(cut)[1].ChangeAsync(true);

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _userService.Received(1).Create(Arg.Any<CreateUserRequestModel>());
        _ = _userService.DidNotReceive().SaveRolesForUser(Arg.Any<SaveRolesForUserRequestModel>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogShown(cut));
        Assert.Equal("jane@eshop.test", cut.Find("#Email").GetAttribute("value"));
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
        await cut.Find("#UserName").ChangeAsync("jane@eshop.test");
        await cut.Find("#Email").ChangeAsync("jane@eshop.test");

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        _ = _userService.DidNotReceive().Create(Arg.Any<CreateUserRequestModel>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    private IRenderedComponent<Create> RenderCreate(Action? onSaveClick = null) =>
        Render<Create>(parameters => parameters
            .Add(p => p.OnSaveClick, onSaveClick ?? (() => { })));

    // One checkbox per role, in the order the role service lists them (the "Roles" heading comes first).
    private static IReadOnlyList<AngleSharp.Dom.IElement> RoleCheckboxes(IRenderedComponent<Create> cut) =>
        cut.FindAll(".modal-body > h4 ~ div input[type=checkbox]");

    // The validation messages rendered right after the input of a field.
    private static string[] MessagesFor(IRenderedComponent<Create> cut, string inputId) =>
        cut.FindAll($"#{inputId} ~ div").Select(message => message.TextContent.Trim()).ToArray();
}
