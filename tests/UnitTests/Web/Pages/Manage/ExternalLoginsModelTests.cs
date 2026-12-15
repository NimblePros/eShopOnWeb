using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.Web.Pages.Manage;
using NSubstitute;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.Pages.Manage;

public class ExternalLoginsModelTests
{
    private const string CurrentPage = "/Manage/ExternalLogins";
    private const string CallbackUrl = "/Manage/ExternalLogins?handler=LinkLoginCallback";

    private readonly ApplicationUser _user = new() { Id = "user-1", UserName = "jdoe@example.com" };
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IAuthenticationService _authenticationService = Substitute.For<IAuthenticationService>();
    private readonly DefaultHttpContext _httpContext;
    private readonly ExternalLoginsModel _model;

    public ExternalLoginsModelTests()
    {
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!,
            Substitute.For<IServiceProvider>(), null!);
        _userManager.GetUserAsync(Arg.Any<ClaimsPrincipal>()).Returns(_user);
        _signInManager = Substitute.For<SignInManager<ApplicationUser>>(
            _userManager, Substitute.For<IHttpContextAccessor>(),
            Substitute.For<IUserClaimsPrincipalFactory<ApplicationUser>>(), null!, null!, null!, null!);
        _signInManager.GetExternalAuthenticationSchemesAsync()
            .Returns(new[] { new AuthenticationScheme("Google", "Google", typeof(IAuthenticationHandler)) });

        var services = Substitute.For<IServiceProvider>();
        services.GetService(typeof(IAuthenticationService)).Returns(_authenticationService);
        _httpContext = new DefaultHttpContext { RequestServices = services };

        _model = new ExternalLoginsModel(_userManager, _signInManager, Substitute.For<IAppLogger<ExternalLoginsModel>>())
        {
            PageContext = new PageContext { HttpContext = _httpContext },
            Url = CreateUrlHelper(_httpContext)
        };
    }

    [Fact]
    public async Task ReturnsRedirectWithErrorWithoutChallengeGivenUnknownProviderToLink()
    {
        var result = await _model.OnPostLinkLoginAsync("NotOffered\r\nForged log line");

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Null(redirect.PageName);
        Assert.Equal("Error: The external login provider is not available.", _model.StatusMessage);
        _signInManager.DidNotReceiveWithAnyArgs().ConfigureExternalAuthenticationProperties(default!, default);
    }

    [Fact]
    public async Task ReturnsChallengeToLinkCallbackGivenOfferedProvider()
    {
        var properties = new AuthenticationProperties { RedirectUri = CallbackUrl };
        _signInManager.ConfigureExternalAuthenticationProperties("Google", CallbackUrl, "user-1").Returns(properties);

        var result = await _model.OnPostLinkLoginAsync("Google");

        var challenge = Assert.IsType<ChallengeResult>(result);
        Assert.Equal("Google", Assert.Single(challenge.AuthenticationSchemes));
        Assert.Same(properties, challenge.Properties);
        await _authenticationService.Received(1).SignOutAsync(
            Arg.Is<HttpContext>(_httpContext), Arg.Is(IdentityConstants.ExternalScheme), Arg.Any<AuthenticationProperties?>());
    }

    [Fact]
    public async Task ReturnsRedirectAndRefreshesSignInGivenNewExternalClaimsOnLinkCallback()
    {
        var info = CreateLoginInfo(new Claim(ClaimTypes.GivenName, "Ada"));
        _signInManager.GetExternalLoginInfoAsync(_user.Id).Returns(info);
        _userManager.AddLoginAsync(_user, info).Returns(IdentityResult.Success);
        _userManager.GetClaimsAsync(_user).Returns(new List<Claim>());
        _userManager.AddClaimAsync(Arg.Is(_user), Arg.Any<Claim>()).Returns(IdentityResult.Success);

        var result = await _model.OnGetLinkLoginCallbackAsync();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Null(redirect.PageName);
        Assert.Equal("The external login was added.", _model.StatusMessage);
        await _userManager.Received(1).AddClaimAsync(
            Arg.Is(_user), Arg.Is<Claim>(c => c.Type == ClaimTypes.GivenName && c.Value == "Ada"));
        await _signInManager.Received(1).RefreshSignInAsync(_user);
        await _authenticationService.Received(1).SignOutAsync(
            Arg.Is<HttpContext>(_httpContext), Arg.Is(IdentityConstants.ExternalScheme), Arg.Any<AuthenticationProperties?>());
    }

    [Fact]
    public async Task ReturnsRedirectWithoutRefreshingSignInGivenClaimsAlreadySyncedOnLinkCallback()
    {
        var info = CreateLoginInfo(new Claim(ClaimTypes.GivenName, "Ada"));
        _signInManager.GetExternalLoginInfoAsync(_user.Id).Returns(info);
        _userManager.AddLoginAsync(_user, info).Returns(IdentityResult.Success);
        _userManager.GetClaimsAsync(_user).Returns(new List<Claim> { new(ClaimTypes.GivenName, "Ada") });

        var result = await _model.OnGetLinkLoginCallbackAsync();

        Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("The external login was added.", _model.StatusMessage);
        await _signInManager.DidNotReceiveWithAnyArgs().RefreshSignInAsync(default!);
    }

    [Fact]
    public async Task ReturnsRedirectWithStatusMessageAndSignsInAgainGivenLoginRemoved()
    {
        _userManager.GetLoginsAsync(_user).Returns(new List<UserLoginInfo> { new("Google", "google-key-1", "Google") });
        _userManager.HasPasswordAsync(_user).Returns(true);
        _userManager.RemoveLoginAsync(_user, "Google", "google-key-1").Returns(IdentityResult.Success);

        var result = await _model.OnPostRemoveLoginAsync("Google", "google-key-1");

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Null(redirect.PageName);
        Assert.Equal("The external login was removed.", _model.StatusMessage);
        await _signInManager.Received(1).SignInAsync(Arg.Is(_user), Arg.Is(false), Arg.Any<string?>());
    }

    [Theory]
    [InlineData("", "google-key-1")]
    [InlineData("Google", "")]
    public async Task ReturnsRedirectWithErrorWithoutRemovingGivenLoginNotSpecified(string loginProvider, string providerKey)
    {
        var result = await _model.OnPostRemoveLoginAsync(loginProvider, providerKey);

        Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("Error: The external login to remove was not specified.", _model.StatusMessage);
        await _userManager.DidNotReceiveWithAnyArgs().RemoveLoginAsync(default!, default!, default!);
    }

    [Fact]
    public async Task ReturnsRedirectWithErrorWithoutRemovingGivenProviderKeyNotOwnedByUser()
    {
        _userManager.GetLoginsAsync(_user).Returns(new List<UserLoginInfo> { new("Google", "google-key-1", "Google") });

        var result = await _model.OnPostRemoveLoginAsync("Google", "someone-elses-key");

        Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("Error: The external login to remove was not found.", _model.StatusMessage);
        await _userManager.DidNotReceiveWithAnyArgs().RemoveLoginAsync(default!, default!, default!);
    }

    [Fact]
    public async Task ReturnsRedirectAfterRemovingLoginGivenNoPasswordButAnotherExternalLogin()
    {
        _userManager.GetLoginsAsync(_user).Returns(new List<UserLoginInfo>
        {
            new("Google", "google-key-1", "Google"),
            new("Microsoft", "microsoft-key-1", "Microsoft")
        });
        _userManager.HasPasswordAsync(_user).Returns(false);
        _userManager.RemoveLoginAsync(_user, "Google", "google-key-1").Returns(IdentityResult.Success);

        var result = await _model.OnPostRemoveLoginAsync("Google", "google-key-1");

        Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("The external login was removed.", _model.StatusMessage);
        await _userManager.Received(1).RemoveLoginAsync(_user, "Google", "google-key-1");
    }

    [Fact]
    public async Task ThrowsWithoutSigningInAgainOrReportingRemovalGivenRemovingLoginFails()
    {
        _userManager.GetLoginsAsync(_user).Returns(new List<UserLoginInfo> { new("Google", "google-key-1", "Google") });
        _userManager.HasPasswordAsync(_user).Returns(true);
        _userManager.RemoveLoginAsync(_user, "Google", "google-key-1").Returns(IdentityResult.Failed(
            new IdentityError { Code = "ConcurrencyFailure", Description = "Optimistic concurrency failure, object has been modified." }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _model.OnPostRemoveLoginAsync("Google", "google-key-1"));

        Assert.Null(_model.StatusMessage);
        await _signInManager.DidNotReceiveWithAnyArgs().SignInAsync(default!, false);
    }

    [Fact]
    public async Task ThrowsWithoutAddingLoginGivenNoExternalLoginInfoOnLinkCallback()
    {
        _signInManager.GetExternalLoginInfoAsync(_user.Id).Returns((ExternalLoginInfo?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _model.OnGetLinkLoginCallbackAsync());

        Assert.Null(_model.StatusMessage);
        await _userManager.DidNotReceiveWithAnyArgs().AddLoginAsync(default!, default!);
    }

    [Fact]
    public async Task ThrowsWithoutSyncingClaimsGivenAddingLoginFailsOnLinkCallback()
    {
        var info = CreateLoginInfo(new Claim(ClaimTypes.GivenName, "Ada"));
        _signInManager.GetExternalLoginInfoAsync(_user.Id).Returns(info);
        _userManager.AddLoginAsync(_user, info).Returns(IdentityResult.Failed(
            new IdentityError { Code = "LoginAlreadyAssociated", Description = "A user with this login already exists." }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _model.OnGetLinkLoginCallbackAsync());

        Assert.Null(_model.StatusMessage);
        await _userManager.DidNotReceiveWithAnyArgs().AddClaimAsync(default!, default!);
        await _signInManager.DidNotReceiveWithAnyArgs().RefreshSignInAsync(default!);
    }

    private static ExternalLoginInfo CreateLoginInfo(params Claim[] claims) =>
        new(new ClaimsPrincipal(new ClaimsIdentity(claims, "Google")), "Google", "google-key-1", "Google");

    private static IUrlHelper CreateUrlHelper(HttpContext httpContext)
    {
        var routeData = new RouteData();
        routeData.Values["page"] = CurrentPage;
        var actionDescriptor = new ActionDescriptor
        {
            RouteValues = new Dictionary<string, string?> { ["page"] = CurrentPage }
        };

        var urlHelper = Substitute.For<IUrlHelper>();
        urlHelper.ActionContext.Returns(new ActionContext(httpContext, routeData, actionDescriptor));
        urlHelper.RouteUrl(Arg.Is<UrlRouteContext>(c => IsLinkLoginCallbackRoute(c))).Returns(CallbackUrl);
        return urlHelper;
    }

    private static bool IsLinkLoginCallbackRoute(UrlRouteContext context) =>
        context.Values is RouteValueDictionary values
        && Equals(values["page"], CurrentPage)
        && Equals(values["handler"], "LinkLoginCallback");
}
