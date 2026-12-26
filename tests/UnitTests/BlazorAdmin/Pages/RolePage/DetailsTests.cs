using System;
using System.Collections.Generic;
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
using DemoUsers = BlazorShared.Authorization.Constants.DemoUsers;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Pages.RolePage;

[Collection("BlazorAdmin components")]
public class DetailsTests : BunitContext
{
    private static readonly UserForMembership Jane = new("jane@eshop.test", "user-jane");
    private static readonly UserForMembership Administrator = new(DemoUsers.ADMINISTRATOR, "user-admin");

    private readonly IRoleManagementService _roleService = Substitute.For<IRoleManagementService>();

    public DetailsTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.HideBodyOverflow).SetResult(string.Empty);
        JSInterop.Setup<string>(JSInteropConstants.ShowBodyOverflow).SetResult(string.Empty);
        Services.AddSingleton(_roleService);
    }

    [Fact]
    public async Task ShowsMembersOfRoleGivenOpened()
    {
        _roleService.GetMembershipByName("Auditors").Returns(Membership(Jane, Administrator));
        var cut = Render<Details>();

        await cut.InvokeAsync(() => cut.Instance.Open("role-1", "Auditors"));

        Assert.True(IsMembersDialogShown(cut));
        Assert.Equal("Auditors Role - Members", cut.Find("h5").TextContent.Trim());
        Assert.Equal(new[] { "jane@eshop.test", DemoUsers.ADMINISTRATOR }, MemberNames(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.HideBodyOverflow);
    }

    [Fact]
    public async Task OffersRemovalForEveryMemberButAdministratorGivenOpened()
    {
        _roleService.GetMembershipByName("Administrators").Returns(Membership(Administrator, Jane));
        var cut = Render<Details>();

        await cut.InvokeAsync(() => cut.Instance.Open("role-admins", "Administrators"));

        Assert.Empty(MemberRow(cut, 0).QuerySelectorAll("button"));
        Assert.Equal("Remove from Role", RemoveButton(cut, 1).TextContent.Trim());
    }

    [Fact]
    public async Task ShowsNoMembersMessageGivenRoleWithoutMembers()
    {
        _roleService.GetMembershipByName("Auditors").Returns(Membership());
        var cut = Render<Details>();

        await cut.InvokeAsync(() => cut.Instance.Open("role-1", "Auditors"));

        Assert.True(IsMembersDialogShown(cut));
        Assert.Equal("No members found.", cut.Find("p").TextContent.Trim());
        Assert.Empty(cut.FindAll("table"));
    }

    [Fact]
    public async Task AsksToConfirmRemovalOfClickedMemberGivenRemoveClicked()
    {
        _roleService.GetMembershipByName("Auditors").Returns(Membership(Jane, Administrator));
        var cut = Render<Details>();
        await cut.InvokeAsync(() => cut.Instance.Open("role-1", "Auditors"));

        await RemoveButton(cut, 0).ClickAsync(new MouseEventArgs());

        var confirmation = cut.FindComponent<DeleteUserFromRole>();
        Assert.True(IsDialogShown(confirmation));
        Assert.Equal("Are you sure you want to REMOVE jane@eshop.test from Auditors?",
            NormalizeSpaces(confirmation.Find("p").TextContent));
        _ = _roleService.DidNotReceive().DeleteUserFromRole(Arg.Any<string>(), Arg.Any<string>());
        Assert.True(IsMembersDialogShown(cut));
    }

    [Fact]
    public async Task RemovesMemberFromListGivenRemovalConfirmed()
    {
        _roleService.GetMembershipByName("Auditors").Returns(Membership(Jane, Administrator), Membership(Administrator));
        var cut = Render<Details>();
        await cut.InvokeAsync(() => cut.Instance.Open("role-1", "Auditors"));
        await RemoveButton(cut, 0).ClickAsync(new MouseEventArgs());
        var confirmation = cut.FindComponent<DeleteUserFromRole>();

        await confirmation.FindAll("button").Single(button => button.TextContent.Trim() == "Delete")
            .ClickAsync(new MouseEventArgs());

        _ = _roleService.Received(1).DeleteUserFromRole("user-jane", "role-1");
        Assert.Equal(new[] { DemoUsers.ADMINISTRATOR }, MemberNames(cut));
        Assert.True(IsDialogHidden(confirmation));
        Assert.True(IsMembersDialogShown(cut));
    }

    [Fact]
    public async Task HidesDialogGivenCloseButtonClicked()
    {
        _roleService.GetMembershipByName("Auditors").Returns(Membership(Jane));
        var cut = Render<Details>();
        await cut.InvokeAsync(() => cut.Instance.Open("role-1", "Auditors"));

        // The first "×" is the members dialog's own; the second belongs to the removal confirmation.
        await cut.FindAll("button").First(button => button.TextContent.Trim() == "×").ClickAsync(new MouseEventArgs());

        Assert.True(IsMembersDialogHidden(cut));
        JSInterop.VerifyInvoke(JSInteropConstants.ShowBodyOverflow);
        _ = _roleService.DidNotReceive().DeleteUserFromRole(Arg.Any<string>(), Arg.Any<string>());
    }

    private static GetRoleMembershipResponseModel Membership(params UserForMembership[] members) => new()
    {
        RoleMembers = new List<UserForMembership>(members),
    };

    private static AngleSharp.Dom.IElement MemberRow(IRenderedComponent<Details> cut, int row) =>
        cut.FindAll("tbody tr")[row];

    private static IEnumerable<string> MemberNames(IRenderedComponent<Details> cut) =>
        cut.FindAll("tbody tr").Select(row => row.QuerySelectorAll("td").First().TextContent.Trim());

    private static AngleSharp.Dom.IElement RemoveButton(IRenderedComponent<Details> cut, int row) =>
        MemberRow(cut, row).QuerySelectorAll("button").Single();

    // The members dialog hosts the removal confirmation, so only the first dialog and the
    // backdrops the confirmation does not render belong to the members dialog itself.
    private static bool IsMembersDialogShown(IRenderedComponent<Details> cut) =>
        cut.Find("div[role=dialog]").GetAttribute("style") == "display:block;"
        && OwnBackdropCount(cut) == 1;

    private static bool IsMembersDialogHidden(IRenderedComponent<Details> cut) =>
        cut.Find("div[role=dialog]").GetAttribute("style")?.StartsWith("display:none", StringComparison.Ordinal) == true
        && OwnBackdropCount(cut) == 0;

    private static int OwnBackdropCount(IRenderedComponent<Details> cut) =>
        cut.FindAll("div.modal-backdrop").Count
        - cut.FindComponent<DeleteUserFromRole>().FindAll("div.modal-backdrop").Count;
}
