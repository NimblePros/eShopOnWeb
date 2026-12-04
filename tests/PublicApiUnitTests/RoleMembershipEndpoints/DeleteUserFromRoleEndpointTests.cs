using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.RoleMembershipEndpoints;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.RoleMembershipEndpoints;

public class DeleteUserFromRoleEndpointTests
{
    private readonly UserManager<ApplicationUser> _userManager = IdentityFakes.UserManager();
    private readonly RoleManager<IdentityRole> _roleManager = IdentityFakes.RoleManager();
    private readonly ApplicationUser _user = new() { Id = "user-id", UserName = "someone@eshop.test" };

    public DeleteUserFromRoleEndpointTests()
    {
        _userManager.FindByIdAsync(_user.Id).Returns(_user);
    }

    [Fact]
    public async Task ReturnsNotFoundWithoutChangesWhenRoleHasNoName()
    {
        var role = new IdentityRole { Id = "role-id", Name = null };
        _roleManager.FindByIdAsync(role.Id).Returns(role);
        var endpoint = Factory.Create<DeleteUserFromRoleEndpoint>(_roleManager, _userManager);

        var result = await endpoint.ExecuteAsync(new DeleteUserFromRoleRequest(_user.Id, role.Id), CancellationToken.None);

        Assert.IsType<NotFound>(result.Result);
        await _userManager.DidNotReceive().RemoveFromRoleAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>());
    }

    [Fact]
    public async Task ReturnsNoContentWhenRemovalSucceeds()
    {
        var role = new IdentityRole { Id = "role-id", Name = "Some Role" };
        _roleManager.FindByIdAsync(role.Id).Returns(role);
        _userManager.RemoveFromRoleAsync(_user, role.Name).Returns(IdentityResult.Success);
        var endpoint = Factory.Create<DeleteUserFromRoleEndpoint>(_roleManager, _userManager);

        var result = await endpoint.ExecuteAsync(new DeleteUserFromRoleRequest(_user.Id, role.Id), CancellationToken.None);

        Assert.IsType<NoContent>(result.Result);
        await _userManager.Received(1).RemoveFromRoleAsync(_user, role.Name);
    }

    [Fact]
    public async Task ReportsIdentityErrorsWhenRemovalFails()
    {
        var role = new IdentityRole { Id = "role-id", Name = "Some Role" };
        _roleManager.FindByIdAsync(role.Id).Returns(role);
        _userManager.RemoveFromRoleAsync(_user, role.Name)
            .Returns(IdentityFakes.Failed("UserNotInRole", "User is not in role 'Some Role'."));
        var endpoint = Factory.Create<DeleteUserFromRoleEndpoint>(_roleManager, _userManager);

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => endpoint.ExecuteAsync(new DeleteUserFromRoleRequest(_user.Id, role.Id), CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal(nameof(DeleteUserFromRoleRequest.RoleId), failure.PropertyName);
        Assert.Equal("User is not in role 'Some Role'.", failure.ErrorMessage);
        Assert.Equal("UserNotInRole", failure.ErrorCode);
    }
}
