using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.UserManagementEndpoints;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.UserManagementEndpoints;

public class UserGetRolesByIdEndpointTests
{
    [Fact]
    public async Task ReturnsNotFoundWhenRolesAreNull()
    {
        var user = new ApplicationUser { Id = "user-id", UserName = "someone@eshop.test" };
        var userManager = IdentityFakes.UserManager();
        userManager.FindByIdAsync(user.Id).Returns(user);
        userManager.GetRolesAsync(user).Returns((IList<string>)null!);
        var endpoint = Factory.Create<UserGetRolesByIdEndpoint>(userManager);

        var result = await endpoint.ExecuteAsync(new GetRolesByUserIdRequest(user.Id), CancellationToken.None);

        Assert.IsType<NotFound>(result.Result);
    }
}
