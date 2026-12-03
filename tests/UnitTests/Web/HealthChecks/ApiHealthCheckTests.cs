using System.Net;
using Microsoft.eShopWeb.UnitTests.Web.Helpers;
using Microsoft.eShopWeb.Web.Configuration;
using Microsoft.eShopWeb.Web.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.HealthChecks;

public class ApiHealthCheckTests
{
    private const string ApiBase = "https://api.test/api/";
    private const string CatalogWithSeedItem = """{"catalogItems":[{"name":".NET Bot Black Sweatshirt"}]}""";

    [Fact]
    public async Task ReturnsHealthyWhenCatalogContainsSeedItem()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, CatalogWithSeedItem);

        var result = await CreateCheck(handler).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public async Task RequestsCatalogItemsFromConfiguredApiBase()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, CatalogWithSeedItem);

        await CreateCheck(handler).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(new Uri($"{ApiBase}catalog-items"), request.RequestUri);
    }

    [Fact]
    public async Task ReturnsUnhealthyWhenCatalogIsMissingSeedItem()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, """{"catalogItems":[]}""");

        var result = await CreateCheck(handler).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    [Fact]
    public async Task ReturnsUnhealthyWithStatusCodeWhenApiFails()
    {
        // Even a body containing the seed item must not count as healthy on a failed response.
        var handler = new StubHttpMessageHandler(HttpStatusCode.ServiceUnavailable, CatalogWithSeedItem);

        var result = await CreateCheck(handler).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Contains(nameof(HttpStatusCode.ServiceUnavailable), result.Description);
    }

    [Fact]
    public async Task ReturnsUnhealthyWithExceptionWhenApiIsUnreachable()
    {
        var failure = new HttpRequestException("connection refused");
        var handler = StubHttpMessageHandler.Throwing(failure);

        var result = await CreateCheck(handler).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Same(failure, result.Exception);
    }

    private static ApiHealthCheck CreateCheck(HttpMessageHandler handler)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(handler, disposeHandler: false));
        var options = Options.Create(new BaseUrlConfiguration { ApiBase = ApiBase });
        return new ApiHealthCheck(options, factory);
    }
}
