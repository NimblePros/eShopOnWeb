using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.UserManagementEndpoints;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.UserManagementEndpoints;

public class SaveRolesForUserEndpointTests
{
    private readonly UserManager<ApplicationUser> _userManager = IdentityFakes.UserManager();
    private readonly RoleManager<IdentityRole> _roleManager = IdentityFakes.RoleManager();
    private readonly ApplicationUser _user = new() { Id = "user-id", UserName = "someone@eshop.test" };

    public SaveRolesForUserEndpointTests()
    {
        _userManager.FindByIdAsync(_user.Id).Returns(_user);
        _userManager.GetRolesAsync(_user).Returns(["Current"]);
        _roleManager.RoleExistsAsync(Arg.Any<string>()).Returns(true);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task RejectsUserWithNoUserNameWithoutChangingRoles(string? userName)
    {
        _user.UserName = userName;

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => CreateEndpoint().ExecuteAsync(Request(add: ["New"], remove: ["Current"]), CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal(nameof(SaveRolesForUserRequest.UserId), failure.PropertyName);
        Assert.Equal("The user has no user name and cannot be updated.", failure.ErrorMessage);
        await _userManager.DidNotReceive().AddToRolesAsync(Arg.Any<ApplicationUser>(), Arg.Any<IEnumerable<string>>());
        await _userManager.DidNotReceive().RemoveFromRolesAsync(Arg.Any<ApplicationUser>(), Arg.Any<IEnumerable<string>>());
    }

    [Fact]
    public async Task ReportsIdentityErrorsAndSkipsRemoveWhenAddFails()
    {
        _userManager.AddToRolesAsync(_user, Arg.Any<IEnumerable<string>>())
            .Returns(IdentityFakes.Failed("AddFailed", "Could not add role."));

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => CreateEndpoint().ExecuteAsync(Request(add: ["New"], remove: ["Current"]), CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal("Could not add role.", failure.ErrorMessage);
        Assert.Equal("AddFailed", failure.ErrorCode);
        await _userManager.DidNotReceive().RemoveFromRolesAsync(Arg.Any<ApplicationUser>(), Arg.Any<IEnumerable<string>>());
    }

    [Fact]
    public async Task RollsBackAddedRolesAndReportsIdentityErrorsWhenRemoveFails()
    {
        _userManager.AddToRolesAsync(_user, Arg.Any<IEnumerable<string>>()).Returns(IdentityResult.Success);
        _userManager.RemoveFromRolesAsync(_user, Arg.Is<IEnumerable<string>>(r => r.SequenceEqual(new[] { "Current" })))
            .Returns(IdentityFakes.Failed("RemoveFailed", "Could not remove role."));
        _userManager.RemoveFromRolesAsync(_user, Arg.Is<IEnumerable<string>>(r => r.SequenceEqual(new[] { "New" })))
            .Returns(IdentityResult.Success);

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => CreateEndpoint().ExecuteAsync(Request(add: ["New"], remove: ["Current"]), CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal("Could not remove role.", failure.ErrorMessage);
        Assert.Equal("RemoveFailed", failure.ErrorCode);
        await _userManager.Received(1).RemoveFromRolesAsync(_user,
            Arg.Is<IEnumerable<string>>(r => r.SequenceEqual(new[] { "New" })));
    }

    [Fact]
    public async Task DoesNotRollBackWhenRemoveFailsAndNothingWasAdded()
    {
        _userManager.RemoveFromRolesAsync(_user, Arg.Any<IEnumerable<string>>())
            .Returns(IdentityFakes.Failed("RemoveFailed", "Could not remove role."));

        await Assert.ThrowsAsync<ValidationFailureException>(
            () => CreateEndpoint().ExecuteAsync(Request(remove: ["Current"]), CancellationToken.None));

        await _userManager.Received(1).RemoveFromRolesAsync(Arg.Any<ApplicationUser>(), Arg.Any<IEnumerable<string>>());
        await _userManager.DidNotReceive().AddToRolesAsync(Arg.Any<ApplicationUser>(), Arg.Any<IEnumerable<string>>());
    }

    private SaveRolesForUserEndpoint CreateEndpoint() => Factory.Create<SaveRolesForUserEndpoint>(_userManager, _roleManager);

    private SaveRolesForUserRequest Request(List<string>? add = null, List<string>? remove = null) => new()
    {
        UserId = _user.Id,
        RolesToAdd = add ?? [],
        RolesToRemove = remove ?? [],
    };
}
