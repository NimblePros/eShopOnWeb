using FastEndpoints;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.RoleMembershipEndpoints;
using NSubstitute;
using PublicApiUnitTests.Helpers;
using Xunit;

namespace PublicApiUnitTests.RoleMembershipEndpoints;

public class RoleMembershipGetByNameEndpointTests
{
    [Fact]
    public async Task ReturnsNotFoundWhenMembersAreNull()
    {
        var userManager = IdentityFakes.UserManager();
        userManager.GetUsersInRoleAsync("Some Role").Returns((IList<ApplicationUser>)null!);
        var endpoint = Factory.Create<RoleMembershipGetByNameEndpoint>(userManager);

        var result = await endpoint.ExecuteAsync(new GetRoleMembershipRequest("Some Role"), CancellationToken.None);

        Assert.IsType<NotFound>(result.Result);
    }
}
