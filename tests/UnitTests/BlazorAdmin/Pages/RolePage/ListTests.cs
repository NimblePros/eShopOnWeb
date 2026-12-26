using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BlazorAdmin.Interfaces;
using BlazorAdmin.JavaScript;
using BlazorAdmin.Models;
using BlazorAdmin.Pages.RolePage;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;
using static Microsoft.eShopWeb.UnitTests.BlazorAdmin.ComponentTestHelpers;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Pages.RolePage;

[Collection("BlazorAdmin components")]
public class ListTests : BunitContext
{
    private readonly IRoleManagementService _roleService = Substitute.For<IRoleManagementService>();

    public ListTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        _roleService.List().Returns(Roles(Auditors(), ProductManagers()));
        _roleService.GetById("role-1").Returns(new GetByIdRoleResponseModel { Role = Auditors() });
        Services.AddSingleton(_roleService);
    }

    [Fact]
    public void ShowsRoleNamesGivenFirstRender()
    {
        var cut = RenderLoadedList();

        Assert.Equal(new[] { "Auditors", "Product Managers" }, RoleNames(cut));
        _ = _roleService.Received(1).List();
    }

    [Fact]
    public async Task AddsCreatedRoleToListGivenCreateSubmitted()
    {
        _roleService.List().Returns(
            Roles(Auditors(), ProductManagers()),
            Roles(Auditors(), ProductManagers(), new Role { Id = "role-3", Name = "Testers" }));
        _roleService.Create(Arg.Any<CreateRoleRequestModel>()).Returns(new CreateRoleResponseModel
        {
            Role = new Role { Id = "role-3", Name = "Testers" },
        });
        var cut = RenderLoadedList();
        await Button(cut, "Create New").ClickAsync(new MouseEventArgs());
        var create = cut.FindComponent<Create>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(create)));

        await create.Find("input").ChangeAsync("Testers");
        await create.Find("form").SubmitAsync(EventArgs.Empty);

        cut.WaitForAssertion(() => Assert.Equal(new[] { "Auditors", "Product Managers", "Testers" }, RoleNames(cut)));
        _ = _roleService.Received(1).Create(Arg.Is<CreateRoleRequestModel>(request => request.Name == "Testers"));
        Assert.True(IsDialogHidden(create));
    }

    [Fact]
    public async Task ShowsRenamedRoleInListGivenEditSaved()
    {
        _roleService.List().Returns(
            Roles(Auditors(), ProductManagers()),
            Roles(new Role { Id = "role-1", Name = "Internal Auditors" }, ProductManagers()));
        var cut = RenderLoadedList();
        await RowButton(cut, 0, "Edit").ClickAsync(new MouseEventArgs());
        var edit = cut.FindComponent<Edit>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(edit)));
        Assert.Equal("Auditors", edit.Find("input").GetAttribute("value"));

        await edit.Find("input").ChangeAsync("Internal Auditors");
        await edit.Find("form").SubmitAsync(EventArgs.Empty);

        cut.WaitForAssertion(() => Assert.Equal(new[] { "Internal Auditors", "Product Managers" }, RoleNames(cut)));
        _ = _roleService.Received(1).Edit(Arg.Is<Role>(role => role.Id == "role-1" && role.Name == "Internal Auditors"));
        Assert.True(IsDialogHidden(edit));
    }

    [Fact]
    public async Task RemovesDeletedRoleFromListGivenDeleteConfirmed()
    {
        _roleService.List().Returns(
            Roles(Auditors(), ProductManagers()),
            Roles(ProductManagers()));
        var cut = RenderLoadedList();
        await RowButton(cut, 0, "Delete").ClickAsync(new MouseEventArgs());
        var delete = cut.FindComponent<Delete>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(delete)));
        Assert.Equal("Delete Auditors", delete.Find("h5").TextContent.Trim());

        await Button(delete, "Delete").ClickAsync(new MouseEventArgs());

        cut.WaitForAssertion(() => Assert.Equal(new[] { "Product Managers" }, RoleNames(cut)));
        _ = _roleService.Received(1).Delete("role-1");
        Assert.True(IsDialogHidden(delete));
    }

    [Fact]
    public async Task ShowsMembersOfClickedRoleGivenManageMembersClicked()
    {
        _roleService.GetMembershipByName("Product Managers").Returns(new GetRoleMembershipResponseModel
        {
            RoleId = "role-2",
            RoleMembers = new List<UserForMembership> { new("jane@eshop.test", "user-jane") },
        });
        var cut = RenderLoadedList();

        await RowButton(cut, 1, "Manage Members").ClickAsync(new MouseEventArgs());

        var details = cut.FindComponent<Details>();
        cut.WaitForAssertion(() => Assert.True(IsDialogShown(details)));
        Assert.Equal("Product Managers Role - Members", details.Find("h5").TextContent.Trim());
        Assert.Equal(new[] { "jane@eshop.test" },
            details.FindAll("tbody tr").Select(row => row.QuerySelectorAll("td").First().TextContent.Trim()));
        Assert.True(IsDialogHidden(cut.FindComponent<Edit>()));
    }

    private IRenderedComponent<List> RenderLoadedList()
    {
        var cut = Render<List>();
        cut.WaitForAssertion(() => Assert.Equal(2, RoleRows(cut).Count()));
        return cut;
    }

    private static Role Auditors() => new() { Id = "role-1", Name = "Auditors" };

    private static Role ProductManagers() => new() { Id = "role-2", Name = "Product Managers" };

    private static RoleListResponseModel Roles(params Role[] roles) => new() { Roles = roles.ToList() };

    // The roles table comes first; the members dialog rendered below it has a table of its own.
    private static IEnumerable<AngleSharp.Dom.IElement> RoleRows(IRenderedComponent<List> cut) =>
        cut.Find("table").QuerySelectorAll("tbody tr");

    private static string[] RoleNames(IRenderedComponent<List> cut) =>
        RoleRows(cut).Select(row => row.QuerySelectorAll("td").First().TextContent.Trim()).ToArray();

    private static AngleSharp.Dom.IElement RowButton(IRenderedComponent<List> cut, int row, string text) =>
        RoleRows(cut).ElementAt(row).QuerySelectorAll("button").Single(button => button.TextContent.Trim() == text);
}
