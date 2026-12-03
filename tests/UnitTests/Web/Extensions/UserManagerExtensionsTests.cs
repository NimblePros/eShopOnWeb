using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.Web.Extensions;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Extensions;

public class UserManagerExtensionsTests
{
    private const string NameClaim = "urn:github:name";
    private const string UrlClaim = "urn:github:url";

    private readonly UserManager<ApplicationUser> _userManager =
        Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null, null, null, null, null, null, null, null);
    private readonly ApplicationUser _user = new() { Id = "user-id", UserName = "demouser" };
    private readonly ClaimsPrincipal _principal = new(new ClaimsIdentity("Identity.Application"));

    [Fact]
    public async Task GetRequiredUserAsyncReturnsSignedInUser()
    {
        _userManager.GetUserAsync(_principal).Returns(_user);

        var result = await _userManager.GetRequiredUserAsync(_principal);

        Assert.Same(_user, result);
    }

    [Fact]
    public async Task GetRequiredUserAsyncThrowsWithUserIdWhenUserNoLongerExists()
    {
        _userManager.GetUserAsync(_principal).Returns((ApplicationUser?)null);
        _userManager.GetUserId(_principal).Returns("deleted-user-id");

        var ex = await Assert.ThrowsAsync<UserNotFoundException>(() => _userManager.GetRequiredUserAsync(_principal));

        Assert.Contains("deleted-user-id", ex.Message);
    }

    [Fact]
    public async Task SaveClaimsAsyncAddsClaimsTheUserDoesNotHave()
    {
        GivenUserClaims();
        var info = CreateLoginInfo(new Claim(NameClaim, "The Octocat"));

        var refreshSignIn = await _userManager.SaveClaimsAsync(ToSync(NameClaim), info, _user);

        Assert.True(refreshSignIn);
        await _userManager.Received(1).AddClaimAsync(_user,
            Arg.Is<Claim>(c => c.Type == NameClaim && c.Value == "The Octocat"));
    }

    [Fact]
    public async Task SaveClaimsAsyncReplacesClaimsWhoseValueChanged()
    {
        var stored = new Claim(NameClaim, "Old Name");
        GivenUserClaims(stored);
        var info = CreateLoginInfo(new Claim(NameClaim, "New Name"));

        var refreshSignIn = await _userManager.SaveClaimsAsync(ToSync(NameClaim), info, _user);

        Assert.True(refreshSignIn);
        await _userManager.Received(1).ReplaceClaimAsync(_user, stored, IsClaim(NameClaim, "New Name"));
        await _userManager.DidNotReceiveWithAnyArgs().AddClaimAsync(default!, default!);
    }

    [Fact]
    public async Task SaveClaimsAsyncLeavesUnchangedClaimsAloneAndDoesNotRefreshSignIn()
    {
        GivenUserClaims(new Claim(NameClaim, "The Octocat"));
        var info = CreateLoginInfo(new Claim(NameClaim, "The Octocat"));

        var refreshSignIn = await _userManager.SaveClaimsAsync(ToSync(NameClaim), info, _user);

        Assert.False(refreshSignIn);
        await _userManager.DidNotReceiveWithAnyArgs().AddClaimAsync(default!, default!);
        await _userManager.DidNotReceiveWithAnyArgs().ReplaceClaimAsync(default!, default!, default!);
    }

    [Fact]
    public async Task SaveClaimsAsyncHandlesEachClaimIndependently()
    {
        var storedUrl = new Claim(UrlClaim, "https://old.test");
        GivenUserClaims(new Claim(NameClaim, "The Octocat"), storedUrl);
        var info = CreateLoginInfo(new Claim(NameClaim, "The Octocat"), new Claim(UrlClaim, "https://new.test"));

        var refreshSignIn = await _userManager.SaveClaimsAsync(ToSync(NameClaim, UrlClaim), info, _user);

        Assert.True(refreshSignIn);
        await _userManager.Received(1).ReplaceClaimAsync(_user, storedUrl, IsClaim(UrlClaim, "https://new.test"));
        await _userManager.Received(1).ReplaceClaimAsync(_user, Arg.Any<Claim>(), Arg.Any<Claim>());
    }

    [Fact]
    public async Task SaveClaimsAsyncThrowsWhenExternalLoginLacksRequestedClaim()
    {
        GivenUserClaims();
        var info = CreateLoginInfo();

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => _userManager.SaveClaimsAsync(ToSync(NameClaim), info, _user));

        await _userManager.DidNotReceiveWithAnyArgs().AddClaimAsync(default!, default!);
    }

    // ClaimsIdentity clones the claims it is given, so match external claims by type and value.
    private static Claim IsClaim(string type, string value) =>
        Arg.Is<Claim>(c => c.Type == type && c.Value == value);

    private void GivenUserClaims(params Claim[] claims) =>
        _userManager.GetClaimsAsync(_user).Returns(claims.ToList());

    private static ExternalLoginInfo CreateLoginInfo(params Claim[] claims) =>
        new(new ClaimsPrincipal(new ClaimsIdentity(claims, "GitHub")), "GitHub", "12345", "GitHub");

    // The dictionary value is unused by SaveClaimsAsync; the external principal is the source of truth.
    private static Dictionary<string, string> ToSync(params string[] claimTypes) =>
        claimTypes.ToDictionary(t => t, _ => string.Empty);
}
