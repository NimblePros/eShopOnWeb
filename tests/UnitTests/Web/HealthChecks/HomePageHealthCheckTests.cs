using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.eShopWeb.UnitTests.Web.Helpers;
using Microsoft.eShopWeb.Web.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.HealthChecks;

public class HomePageHealthCheckTests
{
    private const string HomePageWithSeedItem = "<html><body>.NET Bot Black Sweatshirt</body></html>";

    private readonly IHttpContextAccessor _httpContextAccessor = Substitute.For<IHttpContextAccessor>();

    public HomePageHealthCheckTests()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Scheme = "https";
        httpContext.Request.Host = new HostString("shop.test", 5001);
        _httpContextAccessor.HttpContext.Returns(httpContext);
    }

    [Fact]
    public async Task ReturnsHealthyWhenHomePageShowsSeedItem()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, HomePageWithSeedItem);

        var result = await CreateCheck(handler).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public async Task RequestsHomePageOfCurrentHost()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, HomePageWithSeedItem);

        await CreateCheck(handler).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(new Uri("https://shop.test:5001/"), request.RequestUri);
    }

    [Fact]
    public async Task ReturnsUnhealthyWhenHomePageIsMissingSeedItem()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, "<html><body>Empty catalog</body></html>");

        var result = await CreateCheck(handler).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    [Fact]
    public async Task ReturnsUnhealthyWithStatusCodeWhenHomePageFails()
    {
        var handler = new StubHttpMessageHandler(HttpStatusCode.InternalServerError, HomePageWithSeedItem);

        var result = await CreateCheck(handler).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Contains(nameof(HttpStatusCode.InternalServerError), result.Description);
    }

    [Fact]
    public async Task ReturnsUnhealthyWithExceptionWhenHomePageIsUnreachable()
    {
        var failure = new HttpRequestException("connection refused");

        var result = await CreateCheck(StubHttpMessageHandler.Throwing(failure))
            .CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Same(failure, result.Exception);
    }

    [Fact]
    public async Task ReturnsUnhealthyWithoutRequestWhenThereIsNoHttpContext()
    {
        _httpContextAccessor.HttpContext.Returns((HttpContext?)null);
        var handler = new StubHttpMessageHandler(HttpStatusCode.OK, HomePageWithSeedItem);

        var result = await CreateCheck(handler).CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Empty(handler.Requests);
    }

    private HomePageHealthCheck CreateCheck(HttpMessageHandler handler)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(handler, disposeHandler: false));
        return new HomePageHealthCheck(_httpContextAccessor, factory);
    }
}
