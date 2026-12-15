using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.Http;
using Microsoft.eShopWeb.UnitTests.Web.Helpers;
using Microsoft.eShopWeb.Web.Areas.Identity.Helpers;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Areas.Identity;

public class GitHubClaimsHelperTests
{
    private const string AccessToken = "gho_test_token";
    private const string Issuer = "GitHub";
    private const string UserInformationEndpoint = "https://api.github.test/user";

    [Fact]
    public async Task AddsClaimsFromGitHubUserProfile()
    {
        // GitHub returns the user id as a number.
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK,
            """{"id":12345,"login":"octocat","name":"The Octocat","url":"https://api.github.com/users/octocat"}""");
        var context = CreateContext(handler, authenticated: true);

        await GitHubClaimsHelper.OnOAuthCreatingTicket(context);

        AssertClaim(context, ClaimTypes.NameIdentifier, "12345");
        AssertClaim(context, ClaimsIdentity.DefaultNameClaimType, "octocat");
        AssertClaim(context, "urn:github:name", "The Octocat");
        AssertClaim(context, "urn:github:url", "https://api.github.com/users/octocat");
    }

    [Fact]
    public async Task CallsUserEndpointWithBearerAccessToken()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, """{"id":1}""");
        var context = CreateContext(handler, authenticated: true);

        await GitHubClaimsHelper.OnOAuthCreatingTicket(context);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(new Uri(UserInformationEndpoint), request.RequestUri);
        Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
        Assert.Equal(AccessToken, request.Headers.Authorization?.Parameter);
        Assert.Contains(request.Headers.Accept, a => a.MediaType == "application/json");
    }

    [Fact]
    public async Task SkipsClaimsMissingFromProfile()
    {
        // A GitHub user without a public display name returns "name": null.
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, """{"id":12345,"login":"octocat","name":null}""");
        var context = CreateContext(handler, authenticated: true);

        await GitHubClaimsHelper.OnOAuthCreatingTicket(context);

        Assert.Equal(
            new[] { ClaimTypes.NameIdentifier, ClaimsIdentity.DefaultNameClaimType },
            context.Identity!.Claims.Select(c => c.Type));
    }

    [Fact]
    public async Task AddsNoNameIdentifierGivenProfileWithoutId()
    {
        // An empty NameIdentifier would make every id-less profile map to the same external login key.
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, """{"login":"octocat"}""");
        var context = CreateContext(handler, authenticated: true);

        await GitHubClaimsHelper.OnOAuthCreatingTicket(context);

        Assert.Empty(context.Identity!.FindAll(ClaimTypes.NameIdentifier));
        AssertClaim(context, ClaimsIdentity.DefaultNameClaimType, "octocat");
    }

    [Fact]
    public async Task DoesNothingWhenIdentityIsNotAuthenticated()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, """{"id":12345}""");
        var context = CreateContext(handler, authenticated: false);

        await GitHubClaimsHelper.OnOAuthCreatingTicket(context);

        Assert.Empty(handler.Requests);
        Assert.Empty(context.Identity!.Claims);
    }

    [Fact]
    public async Task ThrowsWhenUserEndpointFails()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.Unauthorized);
        var context = CreateContext(handler, authenticated: true);

        await Assert.ThrowsAsync<HttpRequestException>(() => GitHubClaimsHelper.OnOAuthCreatingTicket(context));

        Assert.Empty(context.Identity!.Claims);
    }

    private static void AssertClaim(OAuthCreatingTicketContext context, string type, string value)
    {
        var claim = Assert.Single(context.Identity!.FindAll(type));
        Assert.Equal(value, claim.Value);
        Assert.Equal(Issuer, claim.Issuer);
    }

    private static OAuthCreatingTicketContext CreateContext(HttpMessageHandler handler, bool authenticated)
    {
        var identity = authenticated ? new ClaimsIdentity("GitHub") : new ClaimsIdentity();
        var options = new OAuthOptions
        {
            UserInformationEndpoint = UserInformationEndpoint,
            ClaimsIssuer = Issuer
        };
        var tokens = OAuthTokenResponse.Success(JsonDocument.Parse($$"""{"access_token":"{{AccessToken}}"}"""));

        return new OAuthCreatingTicketContext(
            new ClaimsPrincipal(identity),
            new AuthenticationProperties(),
            new DefaultHttpContext(),
            new AuthenticationScheme("GitHub", "GitHub", typeof(OAuthHandler<OAuthOptions>)),
            options,
            new HttpClient(handler),
            tokens,
            JsonDocument.Parse("{}").RootElement);
    }
}
