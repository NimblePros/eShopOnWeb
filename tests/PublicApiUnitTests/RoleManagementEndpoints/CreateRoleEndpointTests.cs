using FastEndpoints;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.PublicApi.RoleManagementEndpoints;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.RoleManagementEndpoints;

public class CreateRoleEndpointTests
{
    [Fact]
    public async Task ReportsIdentityErrorsWhenCreateFails()
    {
        var roleManager = IdentityFakes.RoleManager();
        roleManager.FindByNameAsync("New Role").Returns((IdentityRole?)null);
        roleManager.CreateAsync(Arg.Any<IdentityRole>()).Returns(IdentityFakes.Failed("InvalidRoleName", "Role name is invalid."));
        var endpoint = Factory.Create<CreateRoleEndpoint>(roleManager);

        var ex = await Assert.ThrowsAsync<ValidationFailureException>(
            () => endpoint.HandleAsync(new CreateRoleRequest { Name = "New Role" }, CancellationToken.None));

        var failure = Assert.Single(ex.Failures!);
        Assert.Equal(nameof(CreateRoleRequest.Name), failure.PropertyName);
        Assert.Equal("Role name is invalid.", failure.ErrorMessage);
        Assert.Equal("InvalidRoleName", failure.ErrorCode);
        Assert.False(endpoint.HttpContext.Response.HasStarted);
    }
}
