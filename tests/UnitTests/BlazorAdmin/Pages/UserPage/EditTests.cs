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
public class EditTests : BunitContext
{
    private readonly IUserManagementService _userService = Substitute.For<IUserManagementService>();
    private readonly IRoleManagementService _roleService = Substitute.For<IRoleManagementService>();

    public EditTests()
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
        _userService.GetById("user-3").Returns(new GetUserResponseModel { User = Jane() });
        _userService.GetRolesByUserId("user-3").Returns(new GetUserRolesResponseModel
        {
            Roles = new List<string> { "Product Managers" },
        });
        _userService.Update(Arg.Any<UpdateUserRequestModel>()).Returns(new GetUserResponseModel { User = Jane() });
        Services.AddSingleton(_userService);
        Services.AddSingleton(_roleService);
    }

    [Fact]
    public async Task ShowsUserDetailsAndCheckedRolesOfUserGivenOpened()
    {
        var cut = RenderEdit();
        Assert.True(IsDialogHidden(cut));

        await cut.InvokeAsync(() => cut.Instance.Open("user-3"));

        Assert.True(IsDialogShown(cut));
        Assert.Equal("Edit jane@eshop.test", cut.Find("h5").TextContent.Trim());
        Assert.Equal("jane@eshop.test", cut.Find("#UserName").GetAttribute("value"));
        Assert.Equal("jane@eshop.test", cut.Find("#Email").GetAttribute("value"));
        Assert.Equal("555-0100", cut.Find("#PhoneNumber").GetAttribute("value"));
        Assert.Equal(new[] { false, true }, RoleCheckedStates(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);
    }

    [Fact]
    public async Task SavesEditedValuesAndRoleChangesRaisesOnSaveClickAndHidesDialogGivenFormSubmitted()
    {
        var saved = 0;
        var cut = RenderEdit(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("user-3"));
        await cut.Find("#Email").ChangeAsync("jane.doe@eshop.test");
        await RoleCheckboxes(cut)[0].ChangeAsync(true);
        await RoleCheckboxes(cut)[1].ChangeAsync(false);

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _userService.Received(1).Update(Arg.Is<UpdateUserRequestModel>(request =>
            request.User.Id == "user-3"
            && request.User.UserName == "jane@eshop.test"
            && request.User.Email == "jane.doe@eshop.test"));
        _ = _userService.Received(1).SaveRolesForUser(Arg.Is<SaveRolesForUserRequestModel>(request =>
            request.UserId == "user-3"
            && request.RolesToAdd.SequenceEqual(new[] { "Auditors" })
            && request.RolesToRemove.SequenceEqual(new[] { "Product Managers" })));
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Fact]
    public async Task SavesUserWithoutSavingRolesGivenRoleChangeUndone()
    {
        var saved = 0;
        var cut = RenderEdit(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("user-3"));
        await cut.Find("#PhoneNumber").ChangeAsync("555-0199");
        await RoleCheckboxes(cut)[0].ChangeAsync(true);
        await RoleCheckboxes(cut)[0].ChangeAsync(false);

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _userService.Received(1).Update(Arg.Is<UpdateUserRequestModel>(request =>
            request.User.Id == "user-3" && request.User.PhoneNumber == "555-0199"));
        _ = _userService.DidNotReceive().SaveRolesForUser(Arg.Any<SaveRolesForUserRequestModel>());
        Assert.Equal(1, saved);
        Assert.True(IsDialogHidden(cut));
    }

    [Fact]
    public async Task KeepsDialogOpenWithoutSavingRolesGivenServiceReturnsNoUser()
    {
        _userService.Update(Arg.Any<UpdateUserRequestModel>()).Returns((GetUserResponseModel?)null);
        var saved = 0;
        var cut = RenderEdit(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("user-3"));
        await cut.Find("#Email").ChangeAsync("jane.doe@eshop.test");
        await RoleCheckboxes(cut)[0].ChangeAsync(true);

        await cut.Find("form").SubmitAsync(EventArgs.Empty);

        _ = _userService.Received(1).Update(Arg.Any<UpdateUserRequestModel>());
        _ = _userService.DidNotReceive().SaveRolesForUser(Arg.Any<SaveRolesForUserRequestModel>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogShown(cut));
        Assert.Equal("jane.doe@eshop.test", cut.Find("#Email").GetAttribute("value"));
        Assert.Equal(new[] { true, true }, RoleCheckedStates(cut));
        JSInterop.VerifyNotInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    [Theory]
    [InlineData("Cancel")]
    [InlineData("×")]
    public async Task HidesDialogWithoutSavingGivenCancelButtonClicked(string buttonText)
    {
        var saved = 0;
        var cut = RenderEdit(() => saved++);
        await cut.InvokeAsync(() => cut.Instance.Open("user-3"));
        await cut.Find("#Email").ChangeAsync("jane.doe@eshop.test");

        await Button(cut, buttonText).ClickAsync(new MouseEventArgs());

        _ = _userService.DidNotReceive().Update(Arg.Any<UpdateUserRequestModel>());
        _ = _userService.DidNotReceive().SaveRolesForUser(Arg.Any<SaveRolesForUserRequestModel>());
        Assert.Equal(0, saved);
        Assert.True(IsDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
    }

    private IRenderedComponent<Edit> RenderEdit(Action? onSaveClick = null) =>
        Render<Edit>(parameters => parameters
            .Add(p => p.OnSaveClick, onSaveClick ?? (() => { })));

    private static User Jane() => new()
    {
        Id = "user-3",
        UserName = "jane@eshop.test",
        Email = "jane@eshop.test",
        PhoneNumber = "555-0100",
    };

    // One checkbox per role, in the order the role service lists them (the "Roles" heading comes first;
    // the Email Confirmed and Two-Factor checkboxes above it are not role choices).
    private static IReadOnlyList<AngleSharp.Dom.IElement> RoleCheckboxes(IRenderedComponent<Edit> cut) =>
        cut.FindAll(".modal-body > h4 ~ div input[type=checkbox]");

    private static bool[] RoleCheckedStates(IRenderedComponent<Edit> cut) =>
        RoleCheckboxes(cut).Select(checkbox => checkbox.HasAttribute("checked")).ToArray();
}
