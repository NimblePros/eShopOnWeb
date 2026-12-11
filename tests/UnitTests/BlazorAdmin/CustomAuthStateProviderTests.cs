using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BlazorAdmin;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.BlazorAdmin;

public class CustomAuthStateProviderTests
{
    private const string AuthenticatedUser =
        """{"isAuthenticated":true,"nameClaimType":"name","roleClaimType":"role","token":"jwt-token","claims":[{"type":"name","value":"admin@microsoft.com"},{"type":"role","value":"Administrators"}]}""";

    [Fact]
    public async Task ReturnsUserWithNameAndRoleClaimsGivenAuthenticatedUser()
    {
        var (provider, _, handler) = CreateProvider(HttpStatusCode.OK, AuthenticatedUser);

        var state = await provider.GetAuthenticationStateAsync();

        Assert.Equal("https://api.test/User", Assert.Single(handler.RequestedUris));
        var identity = Assert.IsType<ClaimsIdentity>(state.User.Identity);
        Assert.True(identity.IsAuthenticated);
        Assert.Equal(nameof(CustomAuthStateProvider), identity.AuthenticationType);
        Assert.Equal("admin@microsoft.com", identity.Name);
        Assert.True(state.User.IsInRole("Administrators"));
        Assert.False(state.User.IsInRole("Product Managers"));
    }

    [Fact]
    public async Task SetsBearerTokenOnHttpClientGivenAuthenticatedUser()
    {
        var (provider, httpClient, _) = CreateProvider(HttpStatusCode.OK, AuthenticatedUser);

        await provider.GetAuthenticationStateAsync();

        var authorization = httpClient.DefaultRequestHeaders.Authorization;
        Assert.NotNull(authorization);
        Assert.Equal("Bearer", authorization.Scheme);
        Assert.Equal("jwt-token", authorization.Parameter);
    }

    [Fact]
    public async Task ReturnsAuthenticatedUserWithoutClaimsGivenUserWithNoClaims()
    {
        var (provider, _, _) = CreateProvider(HttpStatusCode.OK, """{"isAuthenticated":true,"nameClaimType":"name","roleClaimType":"role","token":"jwt-token"}""");

        var state = await provider.GetAuthenticationStateAsync();

        var identity = Assert.IsType<ClaimsIdentity>(state.User.Identity);
        Assert.True(identity.IsAuthenticated);
        Assert.Empty(identity.Claims);
    }

    [Theory]
    [InlineData((int)HttpStatusCode.OK, """{"isAuthenticated":false}""")]
    [InlineData((int)HttpStatusCode.OK, "null")]
    [InlineData((int)HttpStatusCode.Unauthorized, "")]
    [InlineData((int)HttpStatusCode.OK, "not json")]
    public async Task ReturnsAnonymousUserGivenUnauthenticatedOrFailedCall(int statusCode, string body)
    {
        var (provider, httpClient, handler) = CreateProvider((HttpStatusCode)statusCode, body);

        var state = await provider.GetAuthenticationStateAsync();

        Assert.Single(handler.RequestedUris);
        Assert.NotNull(state.User.Identity);
        Assert.False(state.User.Identity.IsAuthenticated);
        Assert.Empty(state.User.Claims);
        Assert.Null(httpClient.DefaultRequestHeaders.Authorization);
    }

    [Fact]
    public async Task ReturnsCachedUserWithoutHttpCallGivenSecondCallWithinRefreshInterval()
    {
        var (provider, _, handler) = CreateProvider(HttpStatusCode.OK, AuthenticatedUser);

        var first = await provider.GetAuthenticationStateAsync();
        var second = await provider.GetAuthenticationStateAsync();

        Assert.Single(handler.RequestedUris);
        Assert.Same(first.User, second.User);
        Assert.Equal("admin@microsoft.com", second.User.Identity?.Name);
    }

    private static (CustomAuthStateProvider Provider, HttpClient HttpClient, RecordingHandler Handler) CreateProvider(HttpStatusCode statusCode, string body)
    {
        var handler = new RecordingHandler(statusCode, body);
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.test/") };
        return (new CustomAuthStateProvider(httpClient, NullLogger<CustomAuthStateProvider>.Instance), httpClient, handler);
    }

    private sealed class RecordingHandler(HttpStatusCode statusCode, string body) : HttpMessageHandler
    {
        public List<string> RequestedUris { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestedUris.Add(request.RequestUri!.ToString());
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }
}
