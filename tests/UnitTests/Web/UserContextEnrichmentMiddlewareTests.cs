using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.eShopWeb.Web;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web;

public class UserContextEnrichmentMiddlewareTests
{
    private const string UserId = "user-42";

    private readonly ILogger<UserContextEnrichmentMiddleware> _logger =
        Substitute.For<ILogger<UserContextEnrichmentMiddleware>>();

    [Fact]
    public async Task TagsCurrentActivityWithUserIdAndCallsNextGivenSignedInUser()
    {
        var nextCalled = false;
        var middleware = new UserContextEnrichmentMiddleware(_ => { nextCalled = true; return Task.CompletedTask; }, _logger);
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, UserId) }, "Test"))
        };
        using var activity = new Activity("request").Start();

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Equal(UserId, activity.GetTagItem("user.id"));
        _logger.Received(1).BeginScope(Arg.Is<Dictionary<string, object>>(d => Equals(d["UserId"], UserId)));
    }

    [Fact]
    public async Task CallsNextWithinUserScopeGivenSignedInUserAndNoTracingActivity()
    {
        // Without an ActivityListener (tracing disabled) the request runs with no current activity.
        Activity.Current = null;
        var nextCalled = false;
        var middleware = new UserContextEnrichmentMiddleware(_ => { nextCalled = true; return Task.CompletedTask; }, _logger);
        var context = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, UserId) }, "Test"))
        };

        await middleware.InvokeAsync(context);

        Assert.True(nextCalled);
        Assert.Null(Activity.Current);
        _logger.Received(1).BeginScope(Arg.Is<Dictionary<string, object>>(d => Equals(d["UserId"], UserId)));
    }
}
