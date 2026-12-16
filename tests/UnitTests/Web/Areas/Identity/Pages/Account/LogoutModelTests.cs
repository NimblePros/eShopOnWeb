using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.Web.Areas.Identity.Pages.Account;
using Microsoft.eShopWeb.Web.Configuration;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Areas.Identity.Pages.Account;

public class LogoutModelTests
{
    private const string UserName = "throwaway@example.test";
    private const string IdentityKey = "identity-key-123";

    [Fact]
    public async Task CachesRevokedIdentifierCookieGivenSignedInUser()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var fixture = CreateFixture(cache);

        await fixture.Model.OnPost();

        Assert.True(cache.TryGetValue($"{UserName}:{IdentityKey}", out string? cached));
        Assert.Equal(IdentityKey, cached);
    }

    [Fact]
    public async Task ReturnsLocalRedirectGivenReturnUrl()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var fixture = CreateFixture(cache);

        var result = await fixture.Model.OnPost("/basket");

        var redirect = Assert.IsType<LocalRedirectResult>(result);
        Assert.Equal("/basket", redirect.Url);
    }

    [Fact]
    public async Task ReturnsRedirectToIndexAfterSigningOutGivenNoReturnUrl()
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var fixture = CreateFixture(cache);

        var result = await fixture.Model.OnPost();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("/Index", redirect.PageName);
        await fixture.SignInManager.Received(1).SignOutAsync();
        await fixture.AuthenticationService.Received(1).SignOutAsync(
            fixture.HttpContext, CookieAuthenticationDefaults.AuthenticationScheme, Arg.Any<AuthenticationProperties?>());
    }

    private static Fixture CreateFixture(IMemoryCache cache)
    {
        var authenticationService = Substitute.For<IAuthenticationService>();
        var services = Substitute.For<IServiceProvider>();
        services.GetService(typeof(IAuthenticationService)).Returns(authenticationService);

        var httpContext = new DefaultHttpContext
        {
            RequestServices = services,
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Name, UserName)], "Identity.Application"))
        };
        httpContext.Request.Headers.Cookie = $"{ConfigureCookieSettings.IdentifierCookieName}={IdentityKey}";

        var userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        var contextAccessor = Substitute.For<IHttpContextAccessor>();
        contextAccessor.HttpContext.Returns(httpContext);
        var signInManager = Substitute.For<SignInManager<ApplicationUser>>(
            userManager, contextAccessor, Substitute.For<IUserClaimsPrincipalFactory<ApplicationUser>>(),
            null!, null!, null!, null!);

        var model = new LogoutModel(signInManager, NullLogger<LogoutModel>.Instance, cache)
        {
            PageContext = new PageContext { HttpContext = httpContext }
        };

        return new Fixture(model, signInManager, authenticationService, httpContext);
    }

    private sealed record Fixture(
        LogoutModel Model,
        SignInManager<ApplicationUser> SignInManager,
        IAuthenticationService AuthenticationService,
        HttpContext HttpContext);
}
