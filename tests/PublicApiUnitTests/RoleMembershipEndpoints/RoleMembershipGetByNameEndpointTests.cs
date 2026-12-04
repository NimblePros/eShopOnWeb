using FastEndpoints;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.RoleMembershipEndpoints;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.RoleMembershipEndpoints;

public class RoleMembershipGetByNameEndpointTests
{
    [Fact]
    public async Task ReturnsMembersOfTheRole()
    {
        var member = new ApplicationUser { Id = "user-id", UserName = "someone@eshop.test", Email = "someone@eshop.test" };
        var userManager = IdentityFakes.UserManager();
        userManager.GetUsersInRoleAsync("Some Role").Returns([member]);
        var endpoint = Factory.Create<RoleMembershipGetByNameEndpoint>(userManager);

        var result = await endpoint.ExecuteAsync(new GetRoleMembershipRequest("Some Role"), CancellationToken.None);

        var dto = Assert.Single(result.Value!.RoleMembers);
        Assert.Equal(member.Id, dto.Id);
        Assert.Equal(member.UserName, dto.UserName);
    }

    [Fact]
    public async Task ReturnsEmptyListWhenRoleHasNoMembers()
    {
        var userManager = IdentityFakes.UserManager();
        userManager.GetUsersInRoleAsync("Some Role").Returns([]);
        var endpoint = Factory.Create<RoleMembershipGetByNameEndpoint>(userManager);

        var result = await endpoint.ExecuteAsync(new GetRoleMembershipRequest("Some Role"), CancellationToken.None);

        Assert.Empty(result.Value!.RoleMembers);
    }
}
