using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BlazorAdmin.Interfaces;
using BlazorAdmin.JavaScript;
using BlazorAdmin.Models;
using BlazorAdmin.Pages.UserPage;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;
using static Microsoft.eShopWeb.UnitTests.BlazorAdmin.ComponentTestHelpers;
using DemoUsers = BlazorShared.Authorization.Constants.DemoUsers;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Pages.UserPage;

[Collection("BlazorAdmin components")]
public class ListTests : BunitContext
{
    private const string SignedInUserName = "manager@eshop.test";

    private readonly IUserManagementService _userService = Substitute.For<IUserManagementService>();
    private readonly IRoleManagementService _roleService = Substitute.For<IRoleManagementService>();

    public ListTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        AddAuthorization().SetAuthorized(SignedInUserName);
        _userService.List().Returns(Users(Administrator(), Manager(), Jane()));
        _userService.GetById("user-3").Returns(new GetUserResponseModel { User = Jane() });
        _userService.GetRolesByUserId("user-3").Returns(new GetUserRolesResponseModel { Roles = new List<string>() });
        _roleService.List().Returns(new RoleListResponseModel
        {
            Roles = new List<Role> { new() { Id = "role-1", Name = "Auditors" } },
        });
        Services.AddSingleton(_userService);
        Services.AddSingleton(_roleService);
    }

    [Fact]
    public void ShowsUserEmailsWithEditAndDeleteOnlyForOtherUsersGivenFirstRender()
    {
        var cut = RenderLoadedList();

        Assert.Equal(new[] { DemoUsers.ADMINISTRATOR, SignedInUserName, "jane@eshop.test" }, Emails(cut));
        Assert.Empty(RowButtonTexts(cut, 0));
        Assert.Empty(RowButtonTexts(cut, 1));
        Assert.Equal(new[] { "Edit", "Delete" }, RowButtonTexts(cut, 2));
        _ = _userService.Received(1).List();
    }

    [Fact]
    public async Task AddsCreatedUserToListGivenCreateSubmitted()
    {
        _userService.List().Returns(
            Users(Administrator(), Manager(), Jane()),
            Users(Administrator(), Manager(), Jane(), new User { Id = "user-4", UserName = "bob@eshop.test", Email = "bob@eshop.test" }));
        _userService.Create(Arg.Any<CreateUserRequestModel>()).Returns(new CreateUserResponseModel { UserId = "user-4" });
        var cut = RenderLoadedList();
        await Button(cut, "Create New").ClickAsync(new MouseEventArgs());
        var create = cut.FindComponent<Create>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(create)));

        await create.Find("#UserName").ChangeAsync("bob@eshop.test");
        await create.Find("#Email").ChangeAsync("bob@eshop.test");
        await create.Find("form").SubmitAsync(EventArgs.Empty);

        cut.WaitForAssertion(() => Assert.Equal(
            new[] { DemoUsers.ADMINISTRATOR, SignedInUserName, "jane@eshop.test", "bob@eshop.test" }, Emails(cut)));
        _ = _userService.Received(1).Create(Arg.Is<CreateUserRequestModel>(request =>
            request.User.UserName == "bob@eshop.test" && request.User.Email == "bob@eshop.test"));
        Assert.True(IsDialogHidden(create));
    }

    [Fact]
    public async Task ShowsEditedEmailInListGivenEditSaved()
    {
        _userService.List().Returns(
            Users(Administrator(), Manager(), Jane()),
            Users(Administrator(), Manager(), Jane("jane.doe@eshop.test")));
        _userService.Update(Arg.Any<UpdateUserRequestModel>()).Returns(new GetUserResponseModel { User = Jane("jane.doe@eshop.test") });
        var cut = RenderLoadedList();
        await RowButton(cut, 2, "Edit").ClickAsync(new MouseEventArgs());
        var edit = cut.FindComponent<Edit>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(edit)));
        Assert.Equal("Edit jane@eshop.test", edit.Find("h5").TextContent.Trim());

        await edit.Find("#Email").ChangeAsync("jane.doe@eshop.test");
        await edit.Find("form").SubmitAsync(EventArgs.Empty);

        cut.WaitForAssertion(() => Assert.Equal(
            new[] { DemoUsers.ADMINISTRATOR, SignedInUserName, "jane.doe@eshop.test" }, Emails(cut)));
        _ = _userService.Received(1).Update(Arg.Is<UpdateUserRequestModel>(request =>
            request.User.Id == "user-3" && request.User.Email == "jane.doe@eshop.test"));
        Assert.True(IsDialogHidden(edit));
    }

    [Fact]
    public async Task RemovesDeletedUserFromListGivenDeleteConfirmed()
    {
        _userService.List().Returns(
            Users(Administrator(), Manager(), Jane()),
            Users(Administrator(), Manager()));
        var cut = RenderLoadedList();
        await RowButton(cut, 2, "Delete").ClickAsync(new MouseEventArgs());
        var delete = cut.FindComponent<Delete>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(delete)));
        Assert.Equal("Delete jane@eshop.test", delete.Find("h5").TextContent.Trim());

        await Button(delete, "Delete").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Assert.Equal(new[] { DemoUsers.ADMINISTRATOR, SignedInUserName }, Emails(cut)));
        _ = _userService.Received(1).Delete("user-3");
        Assert.True(IsDialogHidden(delete));
    }

    private IRenderedComponent<List> RenderLoadedList()
    {
        var cut = Render<List>();
        cut.WaitForAssertion(() => Assert.Equal(3, UserRows(cut).Count()));
        return cut;
    }

    private static User Administrator() => new()
    {
        Id = "user-1",
        UserName = DemoUsers.ADMINISTRATOR,
        Email = DemoUsers.ADMINISTRATOR,
    };

    private static User Manager() => new() { Id = "user-2", UserName = SignedInUserName, Email = SignedInUserName };

    private static User Jane(string email = "jane@eshop.test") => new()
    {
        Id = "user-3",
        UserName = "jane@eshop.test",
        Email = email,
    };

    private static UserListResponseModel Users(params User[] users) => new() { Users = users.ToList() };

    private static IEnumerable<AngleSharp.Dom.IElement> UserRows(IRenderedComponent<List> cut) =>
        cut.Find("table").QuerySelectorAll("tbody tr");

    private static string[] Emails(IRenderedComponent<List> cut) =>
        UserRows(cut).Select(row => row.QuerySelectorAll("td").First().TextContent.Trim()).ToArray();

    private static string[] RowButtonTexts(IRenderedComponent<List> cut, int row) =>
        UserRows(cut).ElementAt(row).QuerySelectorAll("button").Select(button => button.TextContent.Trim()).ToArray();

    private static AngleSharp.Dom.IElement RowButton(IRenderedComponent<List> cut, int row, string text) =>
        UserRows(cut).ElementAt(row).QuerySelectorAll("button").Single(button => button.TextContent.Trim() == text);
}
