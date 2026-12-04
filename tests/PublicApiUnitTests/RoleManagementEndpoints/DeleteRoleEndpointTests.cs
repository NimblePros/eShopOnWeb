using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.PublicApi.RoleManagementEndpoints;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.RoleManagementEndpoints;

public class DeleteRoleEndpointTests
{
    private readonly RoleManager<IdentityRole> _roleManager = IdentityFakes.RoleManager();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task RejectsRoleWithNoNameWithoutDeletingIt(string? name)
    {
        var role = new IdentityRole { Id = "role-id", Name = name };
        _roleManager.FindByIdAsync(role.Id).Returns(role);
        var endpoint = Factory.Create<DeleteRoleEndpoint>(_roleManager, IdentityFakes.UserManager());

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => endpoint.ExecuteAsync(new DeleteRoleRequest(role.Id), CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal(nameof(DeleteRoleRequest.RoleId), failure.PropertyName);
        Assert.Equal("The role has no name and cannot be deleted.", failure.ErrorMessage);
        await _roleManager.DidNotReceive().DeleteAsync(Arg.Any<IdentityRole>());
    }
}
