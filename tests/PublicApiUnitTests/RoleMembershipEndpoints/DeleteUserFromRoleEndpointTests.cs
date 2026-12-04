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
    [Fact]
    public async Task ReturnsNotFoundWithoutChangesWhenRoleHasNoName()
    {
        var user = new ApplicationUser { Id = "user-id", UserName = "someone@eshop.test" };
        var role = new IdentityRole { Id = "role-id", Name = null };
        var userManager = IdentityFakes.UserManager();
        var roleManager = IdentityFakes.RoleManager();
        userManager.FindByIdAsync(user.Id).Returns(user);
        roleManager.FindByIdAsync(role.Id).Returns(role);
        var endpoint = Factory.Create<DeleteUserFromRoleEndpoint>(roleManager, userManager);

        var result = await endpoint.ExecuteAsync(new DeleteUserFromRoleRequest(user.Id, role.Id), CancellationToken.None);

        Assert.IsType<NotFound>(result.Result);
        await userManager.DidNotReceive().RemoveFromRoleAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>());
    }
}
