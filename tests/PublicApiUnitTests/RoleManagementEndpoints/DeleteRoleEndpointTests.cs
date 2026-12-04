using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.RoleManagementEndpoints;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.RoleManagementEndpoints;

public class DeleteRoleEndpointTests
{
    private readonly RoleManager<IdentityRole> _roleManager = IdentityFakes.RoleManager();
    private readonly UserManager<ApplicationUser> _userManager = IdentityFakes.UserManager();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task RejectsRoleWithNoNameWithoutDeletingIt(string? name)
    {
        var role = new IdentityRole { Id = "role-id", Name = name };
        _roleManager.FindByIdAsync(role.Id).Returns(role);
        var endpoint = Factory.Create<DeleteRoleEndpoint>(_roleManager, _userManager);

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => endpoint.ExecuteAsync(new DeleteRoleRequest(role.Id), CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal(nameof(DeleteRoleRequest.RoleId), failure.PropertyName);
        Assert.Equal("The role has no name and cannot be deleted.", failure.ErrorMessage);
        await _roleManager.DidNotReceive().DeleteAsync(Arg.Any<IdentityRole>());
    }

    [Fact]
    public async Task ReturnsNoContentWhenDeleteSucceeds()
    {
        var role = ArrangeUnassignedRole();
        _roleManager.DeleteAsync(role).Returns(IdentityResult.Success);
        var endpoint = Factory.Create<DeleteRoleEndpoint>(_roleManager, _userManager);

        var result = await endpoint.ExecuteAsync(new DeleteRoleRequest(role.Id), CancellationToken.None);

        Assert.IsType<NoContent>(result.Result);
        await _roleManager.Received(1).DeleteAsync(role);
    }

    [Fact]
    public async Task ReportsIdentityErrorsWhenDeleteFails()
    {
        var role = ArrangeUnassignedRole();
        _roleManager.DeleteAsync(role).Returns(IdentityFakes.Failed("ConcurrencyFailure", "Optimistic concurrency failure."));
        var endpoint = Factory.Create<DeleteRoleEndpoint>(_roleManager, _userManager);

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => endpoint.ExecuteAsync(new DeleteRoleRequest(role.Id), CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal(nameof(DeleteRoleRequest.RoleId), failure.PropertyName);
        Assert.Equal("Optimistic concurrency failure.", failure.ErrorMessage);
        Assert.Equal("ConcurrencyFailure", failure.ErrorCode);
    }

    private IdentityRole ArrangeUnassignedRole()
    {
        var role = new IdentityRole { Id = "role-id", Name = "Unused Role" };
        _roleManager.FindByIdAsync(role.Id).Returns(role);
        _userManager.GetUsersInRoleAsync(role.Name).Returns(new List<ApplicationUser>());
        return role;
    }
}
