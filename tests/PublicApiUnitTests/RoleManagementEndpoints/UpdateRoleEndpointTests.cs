using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.PublicApi.RoleManagementEndpoints;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.RoleManagementEndpoints;

public class UpdateRoleEndpointTests
{
    private readonly RoleManager<IdentityRole> _roleManager = IdentityFakes.RoleManager();

    [Fact]
    public async Task ReportsIdentityErrorsWhenUpdateFails()
    {
        var role = new IdentityRole { Id = "role-id", Name = "Old Name" };
        _roleManager.FindByIdAsync(role.Id).Returns(role);
        _roleManager.FindByNameAsync("New Name").Returns((IdentityRole?)null);
        _roleManager.UpdateAsync(role).Returns(IdentityFakes.Failed("InvalidRoleName", "Role name is invalid."));
        var endpoint = Factory.Create<UpdateRoleEndpoint>(_roleManager);
        var request = new UpdateRoleRequest { Id = role.Id, Name = "New Name" };

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => endpoint.ExecuteAsync(request, CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal(nameof(UpdateRoleRequest.Name), failure.PropertyName);
        Assert.Equal("Role name is invalid.", failure.ErrorMessage);
        Assert.Equal("InvalidRoleName", failure.ErrorCode);
    }
}
