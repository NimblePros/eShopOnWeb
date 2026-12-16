using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using BlazorAdmin.Authorization;
using BlazorAdmin.JavaScript;
using BlazorAdmin.Pages;
using Bunit;
using Microsoft.eShopWeb.UnitTests.Web.Helpers;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin.Pages;

[Collection("BlazorAdmin components")]
public class LogoutTests : BunitContext
{
    private const string LoginPage = "/Identity/Account/Login";
    private const string SignOutFailed = "Sign out failed. Please refresh the page and try again.";
    private const string AntiforgeryToken = """{"token":"antiforgery-token"}""";

    public LogoutTests()
    {
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.Setup<string>(JSInteropConstants.RouteOutside, LoginPage).SetResult(string.Empty);
    }

    [Fact]
    public void SignsOutWithAntiforgeryTokenThenRoutesToLoginGivenLogoutAccepted()
    {
        var handler = new StubHttpMessageHandler(request => request.Method == HttpMethod.Get
            ? JsonResponse(HttpStatusCode.OK, AntiforgeryToken)
            : new HttpResponseMessage(HttpStatusCode.OK));

        var cut = RenderLogout(handler);

        cut.WaitForAssertion(() => JSInterop.VerifyInvoke(JSInteropConstants.RouteOutside));
        Assert.Equal(LoginPage, Assert.Single(JSInterop.VerifyInvoke(JSInteropConstants.RouteOutside).Arguments) as string);
        Assert.Equal(new[] { "GET https://api.test/User/AntiforgeryToken", "POST https://api.test/User/Logout" }, Requests(handler));
        Assert.Equal(new[] { "antiforgery-token" }, handler.Requests[1].Headers.GetValues(AntiforgeryTokenResponse.HeaderName));
        Assert.Empty(cut.FindAll("[role=alert]"));
    }

    [Fact]
    public void ShowsSignOutFailedWithoutRoutingToLoginGivenLogoutRejected()
    {
        var handler = new StubHttpMessageHandler(request => request.Method == HttpMethod.Get
            ? JsonResponse(HttpStatusCode.OK, AntiforgeryToken)
            : new HttpResponseMessage(HttpStatusCode.BadRequest));

        var cut = RenderLogout(handler);

        cut.WaitForAssertion(() => Assert.Equal(SignOutFailed, cut.Find("[role=alert]").TextContent.Trim()));
        Assert.Equal(new[] { "GET https://api.test/User/AntiforgeryToken", "POST https://api.test/User/Logout" }, Requests(handler));
        JSInterop.VerifyNotInvoke(JSInteropConstants.RouteOutside);
    }

    [Fact]
    public void ShowsSignOutFailedWithoutRoutingToLoginGivenNoAntiforgeryTokenReturned()
    {
        // Like the Web app, the fake server rejects a logout that carries no antiforgery token.
        var handler = new StubHttpMessageHandler(request => request.Method == HttpMethod.Get
            ? JsonResponse(HttpStatusCode.OK, "null")
            : new HttpResponseMessage(HasAntiforgeryToken(request) ? HttpStatusCode.OK : HttpStatusCode.BadRequest));

        var cut = RenderLogout(handler);

        cut.WaitForAssertion(() => Assert.Equal(SignOutFailed, cut.Find("[role=alert]").TextContent.Trim()));
        Assert.Equal(new[] { "GET https://api.test/User/AntiforgeryToken", "POST https://api.test/User/Logout" }, Requests(handler));
        Assert.False(HasAntiforgeryToken(handler.Requests[1]));
        JSInterop.VerifyNotInvoke(JSInteropConstants.RouteOutside);
    }

    [Theory]
    [InlineData((int)HttpStatusCode.ServiceUnavailable, "")]
    [InlineData((int)HttpStatusCode.OK, "not json")]
    public void ShowsSignOutFailedWithoutSigningOutGivenAntiforgeryTokenUnavailable(int statusCode, string body)
    {
        var handler = new StubHttpMessageHandler(_ => JsonResponse((HttpStatusCode)statusCode, body));

        var cut = RenderLogout(handler);

        cut.WaitForAssertion(() => Assert.Equal(SignOutFailed, cut.Find("[role=alert]").TextContent.Trim()));
        Assert.Equal(new[] { "GET https://api.test/User/AntiforgeryToken" }, Requests(handler));
        JSInterop.VerifyNotInvoke(JSInteropConstants.RouteOutside);
    }

    private IRenderedComponent<Logout> RenderLogout(StubHttpMessageHandler handler)
    {
        Services.AddSingleton(_ => new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") });
        return Render<Logout>();
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string body) => new(statusCode)
    {
        Content = new StringContent(body, Encoding.UTF8, "application/json"),
    };

    private static bool HasAntiforgeryToken(HttpRequestMessage request) =>
        request.Headers.TryGetValues(AntiforgeryTokenResponse.HeaderName, out var tokens)
        && tokens.Any(token => !string.IsNullOrEmpty(token));

    private static string[] Requests(StubHttpMessageHandler handler) =>
        handler.Requests.Select(request => $"{request.Method} {request.RequestUri}").ToArray();
}
