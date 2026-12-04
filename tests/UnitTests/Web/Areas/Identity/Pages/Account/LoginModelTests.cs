using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.Web.Areas.Identity.Pages.Account;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace Microsoft.eShopWeb.UnitTests.Web.Areas.Identity.Pages.Account;

public class LoginModelTests
{
    private const string Email = "throwaway@example.test";
    private const string Password = "Pass@word1";

    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly IBasketService _basketService = Substitute.For<IBasketService>();
    private readonly IAuthenticationService _authenticationService = Substitute.For<IAuthenticationService>();
    private readonly IUrlHelper _url = Substitute.For<IUrlHelper>();
    private readonly DefaultHttpContext _httpContext;

    public LoginModelTests()
    {
        var services = Substitute.For<IServiceProvider>();
        services.GetService(typeof(IAuthenticationService)).Returns(_authenticationService);
        _httpContext = new DefaultHttpContext { RequestServices = services };

        var userManager = Substitute.For<UserManager<ApplicationUser>>(
            Substitute.For<IUserStore<ApplicationUser>>(), null!, null!, null!, null!, null!, null!, null!, null!);
        var contextAccessor = Substitute.For<IHttpContextAccessor>();
        contextAccessor.HttpContext.Returns(_httpContext);
        _signInManager = Substitute.For<SignInManager<ApplicationUser>>(
            userManager, contextAccessor, Substitute.For<IUserClaimsPrincipalFactory<ApplicationUser>>(),
            null!, null!, null!, null!);
        _signInManager.GetExternalAuthenticationSchemesAsync()
            .Returns((IEnumerable<AuthenticationScheme>)Array.Empty<AuthenticationScheme>());

        _url.Content("~/").Returns("/");
    }

    [Fact]
    public async Task AddsModelErrorGivenErrorMessageFromTempData()
    {
        var model = CreateModel();
        model.ErrorMessage = "Error from external provider: access_denied";

        await model.OnGetAsync("/basket");

        Assert.False(model.ModelState.IsValid);
        var error = Assert.Single(model.ModelState[string.Empty]!.Errors);
        Assert.Equal("Error from external provider: access_denied", error.ErrorMessage);
        Assert.Equal("/basket", model.ReturnUrl);
    }

    [Fact]
    public async Task ReturnsRedirectToLoginWith2faGivenTwoFactorRequired()
    {
        _signInManager.PasswordSignInAsync(Email, Password, false, true).Returns(SignInResult.TwoFactorRequired);
        var model = CreateModel(rememberMe: true);

        var result = await model.OnPostAsync("/basket");

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("./LoginWith2fa", redirect.PageName);
        Assert.NotNull(redirect.RouteValues);
        Assert.Equal("/basket", redirect.RouteValues["ReturnUrl"]);
        Assert.True(redirect.RouteValues["RememberMe"] is true);
    }

    [Fact]
    public async Task ReturnsRedirectToLockoutGivenLockedOutAccount()
    {
        _signInManager.PasswordSignInAsync(Email, Password, false, true).Returns(SignInResult.LockedOut);
        var model = CreateModel();

        var result = await model.OnPostAsync("/basket");

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("./Lockout", redirect.PageName);
        await _basketService.DidNotReceiveWithAnyArgs().TransferBasketAsync(default!, default!);
    }

    [Fact]
    public async Task ReturnsPageWithoutSigningInGivenInvalidModelState()
    {
        var model = CreateModel();
        model.ModelState.AddModelError(nameof(LoginModel.InputModel.Email), "Required");

        var result = await model.OnPostAsync("/basket");

        Assert.IsType<PageResult>(result);
        await _signInManager.DidNotReceiveWithAnyArgs().PasswordSignInAsync(default(string)!, default!, false, false);
    }

    private LoginModel CreateModel(bool rememberMe = false)
    {
        return new LoginModel(_signInManager, NullLogger<LoginModel>.Instance, _basketService)
        {
            Input = new LoginModel.InputModel { Email = Email, Password = Password, RememberMe = rememberMe },
            PageContext = new PageContext { HttpContext = _httpContext },
            Url = _url
        };
    }
}
