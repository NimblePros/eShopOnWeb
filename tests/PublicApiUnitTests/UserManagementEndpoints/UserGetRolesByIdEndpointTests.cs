using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.UserManagementEndpoints;
using Microsoft.eShopWeb.PublicApi.UserManagementEndpoints.Models;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.UserManagementEndpoints;

public class UserGetRolesByIdEndpointTests
{
    [Fact]
    public async Task ReturnsNotFoundWhenUserDoesNotExist()
    {
        var userManager = IdentityFakes.UserManager();
        userManager.FindByIdAsync("missing").Returns((ApplicationUser?)null);
        var endpoint = Factory.Create<UserGetRolesByIdEndpoint>(userManager);

        var result = await endpoint.ExecuteAsync(new GetRolesByUserIdRequest("missing"), CancellationToken.None);

        Assert.IsType<NotFound>(result.Result);
    }

    [Fact]
    public async Task ReturnsRolesOfTheUser()
    {
        var user = new ApplicationUser { Id = "user-id", UserName = "someone@eshop.test" };
        var userManager = IdentityFakes.UserManager();
        userManager.FindByIdAsync(user.Id).Returns(user);
        userManager.GetRolesAsync(user).Returns(["Administrators", "Product Managers"]);
        var endpoint = Factory.Create<UserGetRolesByIdEndpoint>(userManager);

        var result = await endpoint.ExecuteAsync(new GetRolesByUserIdRequest(user.Id), CancellationToken.None);

        var ok = Assert.IsType<Ok<GetUserRolesResponse>>(result.Result);
        Assert.Equal(["Administrators", "Product Managers"], ok.Value!.Roles);
    }

    [Fact]
    public async Task ReturnsEmptyListWhenUserHasNoRoles()
    {
        var user = new ApplicationUser { Id = "user-id", UserName = "someone@eshop.test" };
        var userManager = IdentityFakes.UserManager();
        userManager.FindByIdAsync(user.Id).Returns(user);
        userManager.GetRolesAsync(user).Returns([]);
        var endpoint = Factory.Create<UserGetRolesByIdEndpoint>(userManager);

        var result = await endpoint.ExecuteAsync(new GetRolesByUserIdRequest(user.Id), CancellationToken.None);

        var ok = Assert.IsType<Ok<GetUserRolesResponse>>(result.Result);
        Assert.Empty(ok.Value!.Roles);
    }
}
