using BlazorAdmin.Authorization;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Authorization;

public class UserInfoTests
{
    [Fact]
    public void AnonymousIsUnauthenticatedWithNoTokenOrClaims()
    {
        var anonymous = UserInfo.Anonymous;

        Assert.False(anonymous.IsAuthenticated);
        Assert.Null(anonymous.Token);
        Assert.Null(anonymous.Claims);
    }

    [Fact]
    public void AnonymousIsNotChangedByChangesToAnEarlierInstance()
    {
        var first = UserInfo.Anonymous;
        first.IsAuthenticated = true;
        first.Token = "leaked-token";

        var second = UserInfo.Anonymous;

        Assert.NotSame(first, second);
        Assert.False(second.IsAuthenticated);
        Assert.Null(second.Token);
    }
}
